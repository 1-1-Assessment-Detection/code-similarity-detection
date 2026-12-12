using System.Text.Json;
using System.Text.RegularExpressions;

namespace CodeSimilarity.AIHarness;

/// <summary>
/// Nhờ AI tìm các dòng của bài nộp xuất phát từ template (kể cả khi sinh viên sửa nhẹ).
/// Kết quả AI được đối chiếu lại với nội dung file: số dòng lệch thì sửa, không khớp thì loại.
/// </summary>
public class AiTemplateDetector
{
    // AI báo lệch tối đa bao nhiêu dòng thì còn chấp nhận sửa.
    private const int MaxLineShift = 5;

    private readonly DeepSeekClient _client;

    public AiTemplateDetector(DeepSeekClient client) => _client = client;

    public async Task<TemplateDetectResult> DetectAsync(string templateCode, string submissionCode,
        CancellationToken cancellationToken = default)
    {
        var lines = SplitLines(submissionCode);

        var user = SimilarityPrompts.TemplateCodeDetect_UserPrompt
            .Replace("{TEMPLATE}", templateCode)
            .Replace("{SUBMISSION}", NumberLines(lines));

        var json = await _client.ChatAsync(
            SimilarityPrompts.TemplateCodeDetect_SystemPromt, user, jsonOutput: true, cancellationToken);

        TemplateDetectResult raw;
        try
        {
            raw = JsonSerializer.Deserialize<TemplateDetectResult>(json)
                  ?? throw new InvalidOperationException("AI trả về JSON rỗng.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Không đọc được JSON từ AI: {json}", ex);
        }

        return Verify(raw, lines);
    }

    /// <summary>Đối chiếu từng vùng AI báo với nội dung file gốc.</summary>
    internal static TemplateDetectResult Verify(TemplateDetectResult raw, IReadOnlyList<string> lines)
    {
        var result = new TemplateDetectResult();
        foreach (var r in raw.Regions)
        {
            var start = Locate(lines, r.StartText, r.StartLine);
            var end = Locate(lines, r.EndText, r.EndLine);
            if (start == null || end == null || end < start)
            {
                result.RejectedRegions.Add(r);
                continue;
            }

            result.Regions.Add(new TemplateLineRegion
            {
                StartLine = start.Value,
                EndLine = end.Value,
                StartText = r.StartText,
                EndText = r.EndText,
                Reason = r.Reason,
                Corrected = start != r.StartLine || end != r.EndLine
            });
        }
        result.HasTemplate = result.Regions.Count > 0;
        return result;
    }

    // Tìm dòng (1-based) có nội dung giống `text`, gần `claimedLine` nhất trong khoảng cho phép.
    private static int? Locate(IReadOnlyList<string> lines, string text, int claimedLine)
    {
        var target = Normalize(text);
        if (target.Length == 0)
        {
            return null;
        }

        int? best = null;
        for (var line = Math.Max(1, claimedLine - MaxLineShift);
             line <= Math.Min(lines.Count, claimedLine + MaxLineShift); line++)
        {
            if (Normalize(lines[line - 1]) == target
                && (best == null || Math.Abs(line - claimedLine) < Math.Abs(best.Value - claimedLine)))
            {
                best = line;
            }
        }
        return best;
    }

    private static string Normalize(string s) => Regex.Replace(s, @"\s+", " ").Trim();

    private static List<string> SplitLines(string code) =>
        code.Replace("\r\n", "\n").Split('\n').ToList();

    private static string NumberLines(IReadOnlyList<string> lines) =>
        string.Join("\n", lines.Select((l, i) => $"{i + 1}: {l}"));
}
