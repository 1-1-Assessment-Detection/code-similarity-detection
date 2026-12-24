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
        var templateTokens = string.IsNullOrWhiteSpace(templateCode)
            ? []
            : Tokenizer.Tokenize(templateCode, language);

        // Bước 2b: thuật toán tìm template trong từng bài; bài nào không tìm thấy thì nhờ AI tìm giúp
        var regionsByFile = files.ToDictionary(f => f.Name,
            f => FindRegions(f.Code, templateTokens, language, templateCode));
        var notFound = files.Where(f => templateTokens.Count > 0 && regionsByFile[f.Name].Count == 0).ToList();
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
        // Bước 6: chọn các cặp vùng xám cần AI xem lại
        var aiCandidates = PairSelector.Select(pairs, groups, selection ?? new PairSelectionOptions())
            .Select(p => new PairCheckRequest(p.NameA, p.NameB, cleanedCode[p.NameA], cleanedCode[p.NameB],
                Math.Round(p.Result.Jaccard * 100, 2), ToLineRanges(p.Result.SpansA), ToLineRanges(p.Result.SpansB),
                templateCode, language, classSubmissions))
            .ToList();

        return new PipelineOutput(pairs, groups, skipped, warnings, aiSpans, aiCandidates);
    }

    // Tọa độ đoạn trùng -> khoảng dòng; đoạn kết thúc ở cột 0 thì dòng cuối thực ra là dòng trước đó
    internal static List<LineRange> ToLineRanges(IEnumerable<CodeSpan> spans) =>
        spans.Select(s => new LineRange(s.StartLine, s.EndColumn == 0 && s.EndLine > s.StartLine ? s.EndLine - 1 : s.EndLine)).ToList();

    // Dùng chung khi quét và mở lại bài. Chỉ thử AST trước khi chuyển sang AI nếu khớp token thất bại.
    private static List<MaskRegion> FindRegions(string code, IReadOnlyList<Token> templateTokens,
        string language, string? templateCode)
    {
        if (templateTokens.Count == 0) return [];

        var regions = TokenMatcher.FindTemplateRegions(templateTokens, Tokenizer.Tokenize(code, language))
            .Select(r => new MaskRegion(r.StartLine, r.StartColumn, r.EndLine, r.EndColumn)).ToList();
        if (regions.Count != 0 || templateTokens.Count > MaxShortTemplateTokens || templateCode == null)
            return regions;

        return Tokenizer.FindShortFunctionRegions(templateCode, code, language)
            .Select(r => new MaskRegion(r.First.Line, r.First.Column, r.Last.EndLine, r.Last.EndColumn)).ToList();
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
            var templateTokens = string.IsNullOrWhiteSpace(templateCode) ? [] : Tokenizer.Tokenize(templateCode, language);
            regions = FindRegions(code, templateTokens, language, templateCode);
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
            .Where(p => !IsBlank(p, removed.Lines))
            .OrderBy(s => s.StartLine).ThenBy(s => s.StartColumn)
            .ToList();
    }

    private static bool IsBlank(CodeSpan s, string[] lines)
    {
        for (var line = s.StartLine; line <= s.EndLine && line <= lines.Length; line++)
        {
            var text = lines[line - 1].TrimEnd('\r');
            var from = line == s.StartLine ? Math.Min(s.StartColumn, text.Length) : 0;
            var to = line == s.EndLine ? Math.Min(s.EndColumn, text.Length) : text.Length;
            if (to > from && !string.IsNullOrWhiteSpace(text[from..to])) return false;
        }
        return true;
    }
}
