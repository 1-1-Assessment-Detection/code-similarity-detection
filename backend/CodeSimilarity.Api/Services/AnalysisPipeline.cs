using CodeSimilarity.AIHarness;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.CodeTokenizer;
using CodeSimilarity.Helper;
using CodeSimilarity.Matching;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;

namespace CodeSimilarity.Api.Services;

public record InputFile(string Name, string Code);
public record SkippedFile(string Name, string Reason);
public record PairOutcome(string NameA, string NameB, WinnowingResult Result);

public record PipelineOutput(
    List<PairOutcome> Pairs,
    List<IdenticalGroup> IdenticalGroups,
    List<SkippedFile> Skipped,
    List<string> Warnings,
    Dictionary<string, List<CodeSpan>> AiTemplateRegions,
    List<PairCheckRequest> AiCandidates);

/// <summary>
/// Luồng xử lý một lô bài nộp: tách token (cả template) -> tìm và che template -> xóa comment ->
/// loại bài trống và bài dưới K token -> gom bài trùng 100% -> Winnowing từng cặp. Không đụng DB, không đụng HTTP.
/// </summary>
public static class AnalysisPipeline
{
    public const int K = 8;
    public const int W = 4;

    private const int AiParallelism = 4;
    private const int MaxShortTemplateTokens = 20;

    /// <param name="language">"cpp" hoặc "python"</param>
    /// <param name="ai">Có thể null (chưa cấu hình AI). Chỉ dùng khi thuật toán không tìm thấy template trong bài.</param>
    public static async Task<PipelineOutput> RunAsync(IReadOnlyList<InputFile> files, string? templateCode, string language,
        AiTemplateDetector? ai = null, PairSelectionOptions? selection = null, CancellationToken ct = default)
    {
        var warnings = new List<string>();
        var skipped = new List<SkippedFile>();

        if (string.IsNullOrWhiteSpace(templateCode))
        {
            warnings.Add("Zip không có file template (đặt tên template.cpp hoặc template.py). Phần code khung của đề sẽ bị tính là trùng.");
        }

        // Bước 2: tách token của template
        var template = string.IsNullOrWhiteSpace(templateCode)
            ? null
            : Tokenizer.TokenizeWithImports(templateCode, language);

        // Bước 2b: thuật toán tìm template trong từng bài; bài nào không tìm thấy thì nhờ AI tìm giúp
        var regionsByFile = files.ToDictionary(f => f.Name,
            f => FindRegions(f.Code, template, language, templateCode));
        var notFound = files.Where(f => template?.Tokens.Count > 0 && regionsByFile[f.Name].Count == 0).ToList();
        var aiRegions = new Dictionary<string, List<MaskRegion>>();
        if (notFound.Count > 0)
        {
            if (ai == null)
            {
                warnings.AddRange(notFound.Select(f => $"{f.Name}: không tìm thấy phần template trong bài, giữ nguyên bài để so sánh."));
            }
            else
            {
                var found = await DetectByAiAsync(ai, notFound, templateCode!, language, warnings, ct);
                foreach (var (name, regions) in found)
                {
                    regionsByFile[name] = regions;
                    aiRegions[name] = regions;
                }
            }
        }

        var cleaned = new Dictionary<string, IReadOnlyList<Token>>();
        var cleanedCode = new Dictionary<string, string>();
        // Vùng đã bị xóa khỏi từng bài (template + comment) và các dòng gốc, để cắt khỏi đoạn trùng khi trả tọa độ
        var removed = new Dictionary<string, (string[] Lines, List<CodeSpan> Blanked)>();
        foreach (var file in files)
        {
            // Bước 3-4: che template, xóa comment (giữ nguyên số dòng/cột)
            var code = Clean(file.Code, regionsByFile[file.Name], language);
            removed[file.Name] = (file.Code.Split('\n'), BlankedRuns(file.Code, code));

            var tokens = string.IsNullOrWhiteSpace(code) ? [] : Tokenizer.Tokenize(code, language);
            if (tokens.Count == 0)
            {
                skipped.Add(new SkippedFile(file.Name, "Bài trống (chỉ có template/comment)"));
                continue;
            }
            if (tokens.Count < K)
            {
                // Chỉ còn khai báo thư viện sau khi che template thì không có thân bài để cảnh báo.
                if (regionsByFile[file.Name].Count > 0 && template?.Imports.Count > 0 &&
                    Tokenizer.TokenizeWithImports(code, language).Imports.Sum(i => i.Count) == tokens.Count)
                    continue;
                warnings.Add($"{file.Name}: chỉ có {tokens.Count}/{K} token, bỏ qua Winnowing.");
                continue;
            }
            cleaned[file.Name] = tokens;
            cleanedCode[file.Name] = code;
        }

        // Bước 5: gom bài trùng 100%, rồi Winnowing từng cặp
        var groups = IdenticalGroupFinder.Find(cleaned);
        var profiles = cleaned.ToDictionary(c => c.Key, c => WinnowingMatcher.Prepare(c.Value, K, W));
        var names = profiles.Keys.ToList();
        var pairs = new List<PairOutcome>();
        for (var i = 0; i < names.Count; i++)
        {
            for (var j = i + 1; j < names.Count; j++)
            {
                var result = WinnowingMatcher.Compare(profiles[names[i]], profiles[names[j]]);
                if (result.SharedCount == 0) continue;

                // Đoạn trùng liền nhau trong danh sách token có thể bắc ngang template/comment đã bị xóa, cần cắt bỏ các vùng đó
                result = result with
                {
                    SpansA = Trim(result.SpansA, removed[names[i]]),
                    SpansB = Trim(result.SpansB, removed[names[j]]),
                };
                pairs.Add(new PairOutcome(names[i], names[j], result));
            }
        }

        var aiSpans = aiRegions.ToDictionary(r => r.Key,
            r => r.Value.Select(m => new CodeSpan(m.StartLine, m.StartColumn, m.EndLine, m.EndColumn)).ToList());
        // Code gốc cả lớp (chưa che template/xóa comment) để AI đếm một đoạn code có ở bao nhiêu bài
        var classSubmissions = files.Select(f => new SessionSubmission(f.Name, f.Code)).ToList();
        // Giữ điểm và vùng trùng K8. Tầng 2 chỉ tính K6 khi còn chỗ sau khi chọn ứng viên L4.
        selection ??= new PairSelectionOptions();
        var hashes = new Dictionary<string, HashSet<ulong>>();
        var segments = new Dictionary<string, IReadOnlyList<Token>>();

        HashSet<ulong> ContainmentHashes(string name)
        {
            if (!hashes.TryGetValue(name, out var set))
                hashes[name] = set = WinnowingMatcher.GetFingerprints(cleaned[name], 6, 4).Select(f => f.Hash).ToHashSet();
            return set;
        }

        IReadOnlyList<Token> SegmentTokens(string name)
        {
            if (!segments.TryGetValue(name, out var tokens))
                segments[name] = tokens = SplitAtTemplates(cleaned[name], regionsByFile[name], name);
            return tokens;
        }

        double? Containment(PairOutcome pair)
        {
            ct.ThrowIfCancellationRequested();
            int n = cleaned[pair.NameA].Count, m = cleaned[pair.NameB].Count;
            if (Math.Min(n, m) < 32 || Math.Min(n, m) < .30 * Math.Max(n, m)) return null;
            var a = ContainmentHashes(pair.NameA);
            var b = ContainmentHashes(pair.NameB);
            if (a.Count > b.Count) (a, b) = (b, a);
            if (a.Count == 0) return null;
            return (double)a.Count(b.Contains) / a.Count;
        }

        bool HasCoverage(PairOutcome pair)
        {
            ct.ThrowIfCancellationRequested();
            int n = cleaned[pair.NameA].Count, m = cleaned[pair.NameB].Count;
            var matches = DuplicateSegmentFinder.Find(SegmentTokens(pair.NameA), SegmentTokens(pair.NameB));
            if (!matches.Any(s => s.TokenCount >= 32)) return false;
            int covered = matches.Sum(s => s.TokenCount);
            return (double)covered / Math.Min(n, m) >= .50 && (double)covered / Math.Max(n, m) >= .30;
        }

        var aiCandidates = PairSelector.SelectWithContainment(pairs, groups, selection, Containment, HasCoverage, cleaned, cleanedCode, ct)
            .Select(p => new PairCheckRequest(p.NameA, p.NameB, cleanedCode[p.NameA], cleanedCode[p.NameB],
                Math.Round(p.Result.Jaccard * 100, 2), ToLineRanges(p.Result.SpansA), ToLineRanges(p.Result.SpansB),
                templateCode, language, classSubmissions))
            .ToList();

        return new PipelineOutput(pairs, groups, skipped, warnings, aiSpans, aiCandidates);
    }

    // K6 bỏ qua comment nhưng không nối hai đoạn nằm hai phía của template.
    private static IReadOnlyList<Token> SplitAtTemplates(IReadOnlyList<Token> tokens, List<MaskRegion> regions, string name)
    {
        if (regions.Count == 0) return tokens;
        var ends = regions.Select(r => (r.EndLine, r.EndColumn)).Order().ToArray();
        var result = new List<Token>(tokens.Count);
        int next = 0;
        foreach (var token in tokens)
        {
            int before = next;
            while (next < ends.Length && ends[next].CompareTo((token.Line, token.Column)) <= 0)
                next++;
            if (next > before && result.Count > 0)
                result.Add(new Token("gap", "\0" + name, token.Line, token.Column, token.Line, token.Column));
            result.Add(token);
        }
        return result;
    }

    // Tọa độ đoạn trùng -> khoảng dòng; đoạn kết thúc ở cột 0 thì dòng cuối thực ra là dòng trước đó
    internal static List<LineRange> ToLineRanges(IEnumerable<CodeSpan> spans) =>
        spans.Where(s => (s.StartLine, s.StartColumn).CompareTo((s.EndLine, s.EndColumn)) < 0)
            .Select(s => new LineRange(s.StartLine, s.EndColumn == 0 ? s.EndLine - 1 : s.EndLine))
            .ToList();

    // Dùng chung khi quét và mở lại bài.
    private static List<MaskRegion> FindRegions(string code, TokenizedSource? template,
        string language, string? templateCode)
    {
        if (template == null || template.Tokens.Count == 0) return [];

        var submission = Tokenizer.TokenizeWithImports(code, language);
        var regions = TokenMatcher.FindTemplateRegions(template.Tokens, submission.Tokens);
        if (regions.Count > 0 && template.Imports.Count > 0 && submission.Imports.Count > 0)
            return MatchImports(template, submission, regions);

        if (regions.Count != 0 || template.Tokens.Count > MaxShortTemplateTokens || templateCode == null)
            return regions.Select(r => new MaskRegion(r.StartLine, r.StartColumn, r.EndLine, r.EndColumn)).ToList();

        return Tokenizer.FindShortFunctionRegions(templateCode, code, language)
            .Select(r => new MaskRegion(r.First.Line, r.First.Column, r.Last.EndLine, r.Last.EndColumn)).ToList();
    }

    // Giữ kết quả TokenMatcher cho phần code ngoài các khai báo thư viện.
    private static List<MaskRegion> MatchImports(TokenizedSource template, TokenizedSource submission,
        List<TemplateRegion> regions)
    {
        var tokens = submission.Tokens;
        var masked = new bool[tokens.Count];
        foreach (var r in regions)
            Array.Fill(masked, true, r.StartTokenIndex, r.EndTokenIndex - r.StartTokenIndex + 1);

        var templateCounts = template.Imports.CountBy(i => i.Text).ToDictionary();
        var studentCounts = submission.Imports.CountBy(i => i.Text).ToDictionary();
        foreach (var (start, count, text) in submission.Imports)
        {
            var declaration = masked.AsSpan(start, count);
            if (!templateCounts.TryGetValue(text, out var copies))
                declaration.Clear(); // Sinh viên thêm hoặc sửa khai báo.
            else if (studentCounts[text] <= copies)
                declaration.Fill(true);
            else if (declaration.Contains(false))
                declaration.Clear(); // Có bản lặp, chỉ giữ phần đã được khớp trọn vẹn.
        }

        if (tokens[submission.Imports[0].Start].Text is "import" or "from")
            PreserveMixedImportLines(submission, masked);

        // Gom các token liên tiếp đã đánh dấu thành vùng cần che.
        var result = new List<MaskRegion>();
        for (var i = 0; i < tokens.Count; i++)
        {
            if (!masked[i]) continue;
            var first = tokens[i];
            while (i + 1 < tokens.Count && masked[i + 1]) i++;
            result.Add(new MaskRegion(first.Line, first.Column, tokens[i].EndLine, tokens[i].EndColumn));
        }
        return result;
    }

    // Python: che riêng import trong "import os; keep = 10" làm dư dấu ;
    // hoặc đẩy lệnh còn lại vào một mức thụt đầu dòng mới.
    private static void PreserveMixedImportLines(TokenizedSource submission, bool[] masked)
    {
        var tokens = submission.Tokens;
        var next = 0;
        foreach (var import in submission.Imports)
        {
            if (import.Start < next) continue;
            var start = import.Start;
            while (start > 0 && tokens[start - 1].EndLine == tokens[start].Line) start--;
            next = import.Start + import.Count;
            while (next < tokens.Count && tokens[next - 1].EndLine == tokens[next].Line) next++;
            if (next - start == import.Count) continue;
            var line = masked.AsSpan(start, next - start);
            if (line.Contains(false)) line.Clear();
        }
    }

    // Nhờ AI tìm template trong các bài thuật toán không tìm thấy. AI lỗi hoặc không thấy thì chỉ cảnh báo, không làm hỏng lượt quét.
    private static async Task<Dictionary<string, List<MaskRegion>>> DetectByAiAsync(AiTemplateDetector ai,
        List<InputFile> files, string templateCode, string language, List<string> warnings, CancellationToken ct)
    {
        var found = new Dictionary<string, List<MaskRegion>>();
        var gate = new SemaphoreSlim(AiParallelism);
        var tasks = files.Select(async file =>
        {
            await gate.WaitAsync(ct);
            try
            {
                var result = await ai.DetectAsync(templateCode, file.Code, language, ct);
                return (file.Name, Regions: result.Regions.Select(r =>
                    new MaskRegion(r.StartLine, r.StartColumn, r.EndLine, r.EndColumn)).ToList(), Error: (string?)null);
            }
            // HttpClient hết giờ cũng ném OperationCanceledException: chỉ để lọt ra ngoài khi chính lượt quét bị hủy
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                return (file.Name, Regions: new List<MaskRegion>(), Error: ex.Message);
            }
            finally
            {
                gate.Release();
            }
        }).ToList();

        foreach (var (name, regions, error) in await Task.WhenAll(tasks))
        {
            if (error != null)
                warnings.Add($"{name}: không tìm thấy template bằng thuật toán, nhờ AI thất bại ({error}). Giữ nguyên bài để so sánh.");
            else if (regions.Count == 0)
                warnings.Add($"{name}: không tìm thấy phần template trong bài (kể cả nhờ AI), giữ nguyên bài để so sánh.");
            else
            {
                found[name] = regions;
                warnings.Add($"{name}: thuật toán không tìm thấy template, AI đã tìm thấy {regions.Count} vùng template.");
            }
        }
        return found;
    }

    /// <summary>Code đã che template và xóa comment: ký tự bị xóa thành khoảng trắng, số dòng/cột không đổi.</summary>
    private static string Clean(string code, IEnumerable<MaskRegion> regions, string language)
    {
        var masked = TemplateMasker.Mask(code, regions);
        return CommentStripper.Strip(masked, language == "python" ? CommentSyntax.Python : CommentSyntax.CStyle);
    }

    /// <summary>
    /// Code để hiển thị trên giao diện: đã bỏ template và comment, vẫn giữ nguyên số dòng/cột như tọa độ trả về.
    /// aiRegions: vùng template AI đã tìm lúc quét (nếu có), dùng thay cho thuật toán.
    /// </summary>
    public static string CleanForDisplay(string code, string? templateCode, string language, IEnumerable<CodeSpan>? aiRegions = null)
    {
        var regions = aiRegions?.Select(s => new MaskRegion(s.StartLine, s.StartColumn, s.EndLine, s.EndColumn)).ToList();
        if (regions == null || regions.Count == 0)
        {
            var template = string.IsNullOrWhiteSpace(templateCode) ? null : Tokenizer.TokenizeWithImports(templateCode, language);
            regions = FindRegions(code, template, language, templateCode);
        }
        return Clean(code, regions, language);
    }

    // Tìm các vùng đã bị xóa (ký tự khác khoảng trắng ở bản gốc nhưng thành khoảng trắng sau khi che template/xóa comment).
    // Mỗi dòng gộp thành các đoạn liên tục để cắt cho gọn.
    private static List<CodeSpan> BlankedRuns(string original, string cleaned)
    {
        var o = original.Split('\n');
        var c = cleaned.Split('\n');
        var runs = new List<CodeSpan>();
        for (var line = 0; line < o.Length && line < c.Length; line++)
        {
            var start = -1;
            var end = -1;
            for (var col = 0; col < o[line].Length; col++)
            {
                var changed = !char.IsWhiteSpace(o[line][col]) && (col >= c[line].Length || char.IsWhiteSpace(c[line][col]));
                if (changed)
                {
                    if (start < 0) start = col;
                    end = col + 1;
                }
                else if (!char.IsWhiteSpace(o[line][col]) && start >= 0)
                {
                    runs.Add(new CodeSpan(line + 1, start, line + 1, end)); // gặp code còn giữ lại thì chốt đoạn
                    start = -1;
                }
            }
            if (start >= 0) runs.Add(new CodeSpan(line + 1, start, line + 1, end));
        }
        return runs;
    }

    // Cắt các vùng đã xóa (template, comment) ra khỏi đoạn trùng, rồi bỏ các mảnh chỉ còn khoảng trắng.
    private static List<CodeSpan> Trim(List<CodeSpan> spans, (string[] Lines, List<CodeSpan> Blanked) removed)
    {
        var pieces = spans;
        foreach (var r in removed.Blanked)
        {
            var rs = (r.StartLine, r.StartColumn);
            var re = (r.EndLine, r.EndColumn);
            var next = new List<CodeSpan>();
            foreach (var p in pieces)
            {
                var ps = (p.StartLine, p.StartColumn);
                var pe = (p.EndLine, p.EndColumn);
                if (pe.CompareTo(rs) <= 0 || ps.CompareTo(re) >= 0)
                {
                    next.Add(p); // không giao với vùng đã xóa
                    continue;
                }
                if (ps.CompareTo(rs) < 0) next.Add(new CodeSpan(p.StartLine, p.StartColumn, r.StartLine, r.StartColumn));
                if (pe.CompareTo(re) > 0) next.Add(new CodeSpan(r.EndLine, r.EndColumn, p.EndLine, p.EndColumn));
            }
            pieces = next;
        }

        return pieces
            .Select(p => TrimEdges(p, removed.Lines))
            .OfType<CodeSpan>()
            .OrderBy(s => s.StartLine).ThenBy(s => s.StartColumn)
            .ToList();
    }

    // Giữ tọa độ trên nguồn gốc. Chỉ dò từ hai mép, giữ nguyên dòng trống bên trong.
    private static CodeSpan? TrimEdges(CodeSpan s, string[] lines)
    {
        ReadOnlySpan<char> Line(int line) => lines[line - 1].AsSpan().TrimEnd('\r');

        var end = Math.Min(s.EndLine, lines.Length);
        for (var start = s.StartLine; start <= end; start++)
        {
            var text = Line(start);
            var from = start == s.StartLine ? s.StartColumn : 0;
            var limit = start == s.EndLine ? Math.Min(s.EndColumn, text.Length) : text.Length;
            while (from < limit && char.IsWhiteSpace(text[from])) from++;
            if (from >= limit) continue;

            for (; end >= start; end--)
            {
                var tail = Line(end);
                var to = end == s.EndLine ? Math.Min(s.EndColumn, tail.Length) : tail.Length;
                while (to > 0 && char.IsWhiteSpace(tail[to - 1])) to--;
                if (to > 0) return new CodeSpan(start, from, end, to);
            }
        }
        return null;
    }
}
