using System.Text.Encodings.Web;
using System.Text.Json;
using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>Nhật ký chấm thật của AI Lớp 2 (.jsonl, mỗi dòng một lần thử) và cách dựng "lớp học" khi đo.</summary>
internal static class EvaluationLog
{
    // Để nguyên tiếng Việt và ký hiệu code cho người đọc được
    private static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    /// <summary>
    /// Lớp học khi chấm một cặp: mọi bài tự làm, cộng bài chép của chính cặp đó (5 tự làm + 1 chép, gần tỉ lệ lớp thật 38/45).
    /// Đưa cả các bản chép khác vào thì đoạn code thông dụng bị tính thành hiếm.
    /// </summary>
    public static string[] ClassFor(IEnumerable<string> files, IReadOnlySet<string> copies, string a, string b) =>
        files.Where(f => !copies.Contains(f) || f == a || f == b).ToArray();

    public static IEnumerable<string> Lines(string model, string? reasoningEffort, string problem, string a, string b, string expected, string? level,
        double similarity, IReadOnlyList<string> classSubmissions, PairCheckRun run) =>
        run.Attempts.Select(t => JsonSerializer.Serialize(new
        {
            Model = model, ReasoningEffort = reasoningEffort, t.PromptVersion, Problem = problem, SubmissionA = a, SubmissionB = b,
            ExpectedRisk = expected, Level = level, Layer1Similarity = similarity, ClassSubmissions = classSubmissions,
            FinalRisk = run.Result.Success ? run.Result.RiskLevel : null,
            t.AttemptNo, t.ToolCalls, t.RawResponse, t.ValidationError, t.PromptTokens, t.CompletionTokens, t.LatencyMs,
        }, Json));
}
