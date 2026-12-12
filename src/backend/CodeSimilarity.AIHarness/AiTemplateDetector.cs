using System.Text.Json;

namespace CodeSimilarity.AIHarness;

/// <summary>
/// Nhờ AI tìm các dòng của bài nộp xuất phát từ template (kể cả khi sinh viên sửa nhẹ).
/// </summary>
public class AiTemplateDetector
{
    private readonly DeepSeekClient _client;

    public AiTemplateDetector(DeepSeekClient client) => _client = client;

    public async Task<TemplateDetectResult> DetectAsync(string templateCode, string submissionCode,
        CancellationToken cancellationToken = default)
    {
        var user = SimilarityPrompts.TemplateCodeDetect_UserPrompt
            .Replace("{TEMPLATE}", templateCode)
            .Replace("{SUBMISSION}", submissionCode);

        var json = await _client.ChatAsync(
            SimilarityPrompts.TemplateCodeDetect_SystemPromt, user, jsonOutput: true, cancellationToken);

        try
        {
            return JsonSerializer.Deserialize<TemplateDetectResult>(json)
                   ?? throw new InvalidOperationException("AI trả về JSON rỗng.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Không đọc được JSON từ AI: {json}", ex);
        }
    }
}
