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
    List<string> Warnings);

/// <summary>
/// Luồng xử lý một lô bài nộp: tách token (cả template) -> tìm và che template -> xóa comment ->
/// loại bài trống -> gom bài trùng 100% -> Winnowing từng cặp. Không đụng DB, không đụng HTTP.
/// </summary>
public static class AnalysisPipeline
{
    public const int K = 8;
    public const int W = 4;

    /// <param name="language">"cpp" hoặc "python"</param>
    public static PipelineOutput Run(IReadOnlyList<InputFile> files, string? templateCode, string language)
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

        var cleaned = new Dictionary<string, IReadOnlyList<Token>>();
        // Vùng đã bị xóa khỏi từng bài (template + comment) và các dòng gốc, để cắt khỏi đoạn trùng khi trả tọa độ
        var removed = new Dictionary<string, (string[] Lines, List<CodeSpan> Blanked)>();
        foreach (var file in files)
        {
            // Bước 2-4: tách token, tìm và che template, xóa comment (giữ nguyên số dòng/cột)
            var code = Clean(file.Code, templateTokens, language, out var templateMissing);
            if (templateMissing)
            {
                warnings.Add($"{file.Name}: không tìm thấy phần template trong bài, giữ nguyên bài để so sánh.");
            }
            removed[file.Name] = (file.Code.Split('\n'), BlankedRuns(file.Code, code));

            if (EmptySubmissionChecker.IsEmpty(code, language))
            {
                skipped.Add(new SkippedFile(file.Name, "Bài trống (chỉ có template/comment)"));
                continue;
            }
            cleaned[file.Name] = Tokenizer.Tokenize(code, language);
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

        return new PipelineOutput(pairs, groups, skipped, warnings);
    }

    /// <summary>
    /// Code đã che template và xóa comment: ký tự bị xóa thành khoảng trắng, số dòng/cột không đổi.
    /// templateMissing = true nếu có template nhưng không tìm thấy trong bài.
    /// </summary>
    private static string Clean(string code, IReadOnlyList<Token> templateTokens, string language, out bool templateMissing)
    {
        var regions = templateTokens.Count == 0
            ? []
            : TokenMatcher.FindTemplateRegions(templateTokens, Tokenizer.Tokenize(code, language));
        templateMissing = templateTokens.Count > 0 && regions.Count == 0;

        var masked = TemplateMasker.Mask(code,
            regions.Select(r => new MaskRegion(r.StartLine, r.StartColumn, r.EndLine, r.EndColumn)));
        return CommentStripper.Strip(masked, language == "python" ? CommentSyntax.Python : CommentSyntax.CStyle);
    }

    /// <summary>Code để hiển thị trên giao diện: đã bỏ template và comment, vẫn giữ nguyên số dòng/cột như tọa độ trả về.</summary>
    public static string CleanForDisplay(string code, string? templateCode, string language)
    {
        var templateTokens = string.IsNullOrWhiteSpace(templateCode) ? [] : Tokenizer.Tokenize(templateCode, language);
        return Clean(code, templateTokens, language, out _);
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
