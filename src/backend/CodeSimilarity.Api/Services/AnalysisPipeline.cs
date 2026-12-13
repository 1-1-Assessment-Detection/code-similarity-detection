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
        var syntax = language == "python" ? CommentSyntax.Python : CommentSyntax.CStyle;

        // Bước 2: tách token của template
        var templateTokens = string.IsNullOrWhiteSpace(templateCode)
            ? []
            : Tokenizer.Tokenize(templateCode, language);

        var cleaned = new Dictionary<string, IReadOnlyList<Token>>();
        foreach (var file in files)
        {
            // Bước 2-3: tách token cả bài (gồm template) rồi tìm vùng template
            var fullTokens = Tokenizer.Tokenize(file.Code, language);
            var regions = templateTokens.Count == 0
                ? []
                : TokenMatcher.FindTemplateRegions(templateTokens, fullTokens);
            if (templateTokens.Count > 0 && regions.Count == 0)
            {
                warnings.Add($"{file.Name}: không tìm thấy phần template trong bài, giữ nguyên bài để so sánh.");
            }

            // Bước 4: che template, xóa comment (giữ nguyên số dòng/cột), tách token lại
            var masked = TemplateMasker.Mask(file.Code,
                regions.Select(r => new MaskRegion(r.StartLine, r.StartColumn, r.EndLine, r.EndColumn)));
            var code = CommentStripper.Strip(masked, syntax);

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
                if (result.SharedCount > 0) pairs.Add(new PairOutcome(names[i], names[j], result));
            }
        }

        return new PipelineOutput(pairs, groups, skipped, warnings);
    }
}
