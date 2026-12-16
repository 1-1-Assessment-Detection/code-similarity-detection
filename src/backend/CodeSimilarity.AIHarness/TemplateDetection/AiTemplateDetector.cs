using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using CodeSimilarity.CodeTokenizer;

namespace CodeSimilarity.AIHarness;

/// <summary>
/// Nhờ AI chọn các "ứng viên" của bài nộp xuất phát từ template.
/// AI chỉ trả về ID; hệ thống xác minh ID rồi tra tọa độ từ Tree-sitter để che.
/// </summary>
public class AiTemplateDetector
{
    private readonly DeepSeekClient _client;

    public AiTemplateDetector(DeepSeekClient client) => _client = client;

    public async Task<TemplateDetectResult> DetectAsync(string templateCode, string submissionCode, string language,
        CancellationToken cancellationToken = default)
    {
        var candidates = CandidateExtractor.Extract(submissionCode, language);
        var numbered = NumberLines(SplitLines(submissionCode));
        var candidateList = FormatCandidates(candidates);

        // Chuỗi ngẫu nhiên gắn vào tên thẻ: code sinh viên không thể đoán để "đóng thẻ" giả.
        string nonce;
        do
        {
            nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
        } while (templateCode.Contains(nonce) || numbered.Contains(nonce) || candidateList.Contains(nonce));

        var system = PromptLibrary.Load("TemplateDetection/system.txt").Replace("{NONCE}", nonce);

        // Thay 1 lượt bằng regex để nội dung code chứa "{SUBMISSION}"... không bị thay lần 2.
        var user = Regex.Replace(
            PromptLibrary.Load("TemplateDetection/user.txt"),
            @"\{(NONCE|TEMPLATE|SUBMISSION|CANDIDATES)\}",
            m => m.Groups[1].Value switch
            {
                "NONCE" => nonce,
                "TEMPLATE" => templateCode,
                "SUBMISSION" => numbered,
                _ => candidateList
            });

        var json = await _client.ChatAsync(system, user, jsonOutput: true, cancellationToken);

        AiTemplateResponse raw;
        try
        {
            raw = JsonSerializer.Deserialize<AiTemplateResponse>(json)
                  ?? throw new InvalidOperationException("AI trả về JSON rỗng.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Không đọc được JSON từ AI: {json}", ex);
        }

        return Verify(raw, candidates);
    }

    /// <summary>Xác minh ID AI trả về có thật trong danh sách ứng viên, rồi tra tọa độ và gộp vùng liền kề.</summary>
    internal static TemplateDetectResult Verify(AiTemplateResponse raw, IReadOnlyList<Candidate> candidates)
    {
        var result = new TemplateDetectResult { Status = raw.Status, RawIds = [.. raw.CandidateIds] };
        var byId = candidates.Select((c, i) => (c, i)).ToDictionary(x => x.c.Id, x => x.i);

        var accepted = new SortedSet<int>();
        foreach (var id in raw.CandidateIds.Select(s => s?.Trim() ?? ""))
        {
            if (byId.TryGetValue(id, out var index)) accepted.Add(index);
            else result.RejectedIds.Add(id);
        }

        result.Candidates = accepted.Select(i => candidates[i]).ToList();

        // Gộp các ứng viên đứng liền nhau trong file thành 1 vùng.
        var group = new List<int>();
        foreach (var index in accepted)
        {
            if (group.Count > 0 && index != group[^1] + 1)
            {
                result.Regions.Add(ToRegion(group, candidates));
                group.Clear();
            }
            group.Add(index);
        }
        if (group.Count > 0) result.Regions.Add(ToRegion(group, candidates));

        return result;
    }

    private static CoveredRegion ToRegion(List<int> group, IReadOnlyList<Candidate> candidates)
    {
        var first = candidates[group[0]];
        var last = candidates[group[^1]];
        return new CoveredRegion(group.Select(i => candidates[i].Id).ToList(),
            first.Line, first.Column, last.EndLine, last.EndColumn);
    }

    private static string FormatCandidates(IReadOnlyList<Candidate> candidates) =>
        string.Join("\n", candidates.Select(c =>
            $"[{c.Id}] lines {c.Line}-{c.EndLine}:\n{c.Text}"));

    private static List<string> SplitLines(string code) =>
        code.Replace("\r\n", "\n").Split('\n').ToList();

    private static string NumberLines(IReadOnlyList<string> lines) =>
        string.Join("\n", lines.Select((l, i) => $"{i + 1}: {l}"));
}
