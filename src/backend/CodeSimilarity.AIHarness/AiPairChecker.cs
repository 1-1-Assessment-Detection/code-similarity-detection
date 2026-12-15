using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using CodeSimilarity.AIHarness.Models;

namespace CodeSimilarity.AIHarness;

/// <summary>Một lần AI gọi tool: tên, tham số AI gửi, kết quả đã trả lại cho AI.</summary>
public sealed record AiToolCallLog(string Name, string Arguments, string Result);

/// <summary>Log một lần thử (một vòng Self-check), cùng hình dạng với bảng ai_attempts.</summary>
/// <param name="ValidationError">Lỗi Self-check hoặc lỗi gọi API; null = câu trả lời hợp lệ.</param>
public sealed record AiAttemptLog(
    int AttemptNo, string PromptVersion, IReadOnlyList<AiToolCallLog> ToolCalls, string? RawResponse,
    string? ValidationError, int PromptTokens, int CompletionTokens, long LatencyMs);

/// <summary>Kết quả cho API kèm log chi tiết từng lần thử (dùng cho đo đạc và ghi ai_attempts).</summary>
public sealed record PairCheckRun(PairCheckResult Result, IReadOnlyList<AiAttemptLog> Attempts);

/// <summary>
/// AI Lớp 2: AI chấm một cặp bài vùng xám, tự gọi công cụ tra cứu, trả JSON 3 trường và phải qua Self-check.
/// Sai thì gửi lỗi lại cho AI, tối đa <see cref="MaxAttempts"/> lần; vẫn sai hoặc lỗi mạng thì Success = false.
/// </summary>
public sealed class AiPairChecker(DeepSeekClient client) : IPairChecker
{
    public const int MaxAttempts = 3;
    public const int MaxToolRounds = 5;
    private const int MaxLoggedResultLength = 2000;

    private static readonly Regex LineBreak = new(@"\r\n|\r|\n");

    public async Task<PairCheckResult> CheckAsync(PairCheckRequest request, CancellationToken cancellationToken = default) =>
        (await RunAsync(request, null, cancellationToken)).Result;

    /// <param name="classContext">Code gốc cả lớp để AI đếm tần suất; null thì AI chỉ có 2 công cụ.</param>
    public async Task<PairCheckRun> RunAsync(PairCheckRequest request, ScanSessionContext? classContext = null,
        CancellationToken cancellationToken = default)
    {
        var linesA = Lines(request.CodeA);
        var linesB = Lines(request.CodeB);
        var tools = new PairCheckTools(request, classContext);
        var nonce = Guid.NewGuid().ToString("N")[..12];
        var messages = new List<ChatMessage>
        {
            ChatMessage.System(PairCheckPromptV2.SystemPrompt.Replace("{NONCE}", nonce)),
            ChatMessage.User(PairCheckPromptV2.UserPrompt
                .Replace("{NONCE}", nonce)
                .Replace("{LANGUAGE}", request.Language)
                .Replace("{SIMILARITY}", request.Similarity.ToString("0.##", CultureInfo.InvariantCulture))
                .Replace("{LINES_A}", linesA.Length.ToString())
                .Replace("{LINES_B}", linesB.Length.ToString())
                .Replace("{CODE_A}", Numbered(linesA))
                .Replace("{CODE_B}", Numbered(linesB))),
        };

        var log = new List<AiAttemptLog>();
        for (var attemptNo = 1; attemptNo <= MaxAttempts; attemptNo++)
        {
            var watch = Stopwatch.StartNew();
            var toolLog = new List<AiToolCallLog>();
            int promptTokens = 0, completionTokens = 0;
            string? raw = null;
            try
            {
                for (var round = 0; ; round++)
                {
                    var allowTools = round < MaxToolRounds;
                    var completion = await client.CompleteAsync(messages, allowTools ? tools.Definitions : null,
                        jsonOutput: true, cancellationToken);
                    promptTokens += completion.Usage?.PromptTokens ?? 0;
                    completionTokens += completion.Usage?.CompletionTokens ?? 0;
                    messages.Add(completion.Message);

                    if (completion.Message.ToolCalls is not { Count: > 0 } calls)
                    {
                        raw = completion.Message.Content ?? "";
                        break;
                    }

                    // Mọi tool_call phải có lượt trả lời, kể cả khi đã hết lượt (nếu không API sẽ báo lỗi ở lần gửi sau)
                    foreach (var call in calls)
                    {
                        var result = allowTools
                            ? tools.Execute(call.Function.Name, call.Function.Arguments)
                            : "LỖI: đã hết lượt gọi công cụ.";
                        messages.Add(ChatMessage.ToolResult(call.Id, result));
                        toolLog.Add(new AiToolCallLog(call.Function.Name, call.Function.Arguments, Truncate(result)));
                    }
                    if (!allowTools)
                    {
                        raw = completion.Message.Content ?? "";
                        break;
                    }
                    if (round + 1 == MaxToolRounds) messages.Add(ChatMessage.User(PairCheckPromptV2.FinalAnswerPrompt));
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or JsonException
                                           || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                var error = $"Gọi AI thất bại: {ex.Message}";
                log.Add(new AiAttemptLog(attemptNo, PairCheckPromptV2.Version, toolLog, raw, error,
                    promptTokens, completionTokens, watch.ElapsedMilliseconds));
                return new PairCheckRun(Failed(attemptNo, error), log);
            }

            var errors = SelfCheck.Validate(raw, linesA.Length, linesB.Length);
            var errorText = errors.Count == 0 ? null : string.Join("\n", errors.Select(e => "- " + e));
            log.Add(new AiAttemptLog(attemptNo, PairCheckPromptV2.Version, toolLog, raw, errorText,
                promptTokens, completionTokens, watch.ElapsedMilliseconds));

            if (errorText == null) return new PairCheckRun(Parse(raw, request, attemptNo), log);

            messages.Add(ChatMessage.User(PairCheckPromptV2.RetryPrompt
                .Replace("{ERRORS}", errorText)
                .Replace("{LINES_A}", linesA.Length.ToString())));
        }

        return new PairCheckRun(Failed(MaxAttempts,
            $"Câu trả lời của AI không qua Self-check sau {MaxAttempts} lần: {log[^1].ValidationError}"), log);
    }

    // Đã qua Self-check nên cấu trúc JSON chắc chắn đúng
    private static PairCheckResult Parse(string json, PairCheckRequest request, int attempts)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var matched = root.GetProperty("matched_lines").EnumerateArray()
            .Select(m => new LineRange(m.GetProperty("from_line").GetInt32(), m.GetProperty("to_line").GetInt32()))
            .ToList();
        return new PairCheckResult(true, root.GetProperty("risk_level").GetString()!, matched, request.SegmentsB,
            root.GetProperty("ai_explanation").GetString()!, PairCheckPromptV2.Version, attempts);
    }

    private static PairCheckResult Failed(int attempts, string error) =>
        new(false, "", [], [], "", PairCheckPromptV2.Version, attempts, error);

    // Các dòng của bài; bỏ dòng trống cuối file do ký tự xuống dòng cuối cùng tạo ra
    private static string[] Lines(string code)
    {
        var lines = LineBreak.Split(code);
        return lines.Length > 1 && lines[^1].Length == 0 ? lines[..^1] : lines;
    }

    private static string Numbered(string[] lines) =>
        string.Join("\n", lines.Select((line, i) => $"{i + 1}: {line.TrimEnd()}"));

    private static string Truncate(string text) =>
        text.Length <= MaxLoggedResultLength ? text : text[..MaxLoggedResultLength] + "...";
}
