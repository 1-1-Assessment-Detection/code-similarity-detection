using CodeSimilarity.CodeTokenizer;

namespace CodeSimilarity.Matching;

/// <summary>Kết quả tách bài: các bài có code thật và các bài trống (chỉ có template/comment/khoảng trắng).</summary>
public record EmptyCheckResult(Dictionary<string, string> Valid, List<string> Empty);

/// <summary>
/// Kiểm tra bài nộp sau khi đã che template: nếu không còn code nào do sinh viên viết thì coi là bài trống.
/// Bài trống phải bị loại trước khi so sánh, nếu không các bài trống sẽ "trùng 100%" với nhau.
/// </summary>
public static class EmptySubmissionChecker
{
    /// <summary>True nếu code đã che template không còn token nào (comment và khoảng trắng không tính).</summary>
    public static bool IsEmpty(string maskedCode, string language)
    {
        if (string.IsNullOrWhiteSpace(maskedCode))
        {
            return true;
        }

        return CodeTokenizer.CodeTokenizer.Tokenize(maskedCode, language).Count == 0;
    }

    /// <summary>Tách danh sách bài (id -> code đã che template) thành bài hợp lệ và bài trống.</summary>
    public static EmptyCheckResult Split(IReadOnlyDictionary<string, string> maskedSubmissions, string language)
    {
        var valid = new Dictionary<string, string>();
        var empty = new List<string>();

        foreach (var (id, code) in maskedSubmissions)
        {
            if (IsEmpty(code, language)) empty.Add(id);
            else valid[id] = code;
        }

        return new EmptyCheckResult(valid, empty);
    }
}
