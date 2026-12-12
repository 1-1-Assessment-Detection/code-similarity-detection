namespace CodeSimilarity.AIHarness;

/// <summary>
/// Nhờ AI kiểm tra phần trùng/tương tự giữa 2 bài nộp.
/// Code đưa vào nên là code đã che vùng template (kết quả từ CodeSimilarity.Matching).
/// </summary>
public class AiSimilarityChecker
{
    private readonly DeepSeekClient _client;

    public AiSimilarityChecker(DeepSeekClient client) => _client = client;

    /// <returns>Nội dung AI trả lời (nguyên văn, định dạng phụ thuộc prompt).</returns>
    public Task<string> CheckAsync(string codeA, string codeB, bool jsonOutput = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(SimilarityPrompts.UserPrompt))
        {
            throw new InvalidOperationException("Chưa điền prompt trong SimilarityPrompts.");
        }

        var user = SimilarityPrompts.UserPrompt
            .Replace("{CODE_A}", codeA)
            .Replace("{CODE_B}", codeB);

        return _client.ChatAsync(SimilarityPrompts.CodeSimilarityDetect_SystemPrompt, user, jsonOutput, cancellationToken);
    }
}
