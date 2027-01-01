using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.AIHarness.Tools;

namespace CodeSimilarity.AIHarness;

/// <summary>Một lần AI gọi tool: tên, tham số AI gửi, kết quả đã trả lại cho AI.</summary>
public sealed record AiToolCallLog(string Name, string Arguments, string Result);

/// <summary>Log một lần thử (một vòng Self-check), cùng hình dạng với bảng ai_attempts.</summary>
/// <param name="ValidationError">Lỗi Self-check hoặc lỗi gọi API; null = câu trả lời hợp lệ.</param>
/// <param name="CacheHitTokens">Phần PromptTokens dịch vụ AI lấy từ bộ đệm (rẻ hơn); bảng ai_attempts chưa có cột này.</param>
public sealed record AiAttemptLog(
    int AttemptNo, string PromptVersion, IReadOnlyList<AiToolCallLog> ToolCalls, string? RawResponse,
    string? ValidationError, int PromptTokens, int CompletionTokens, long LatencyMs, int CacheHitTokens = 0);

/// <summary>Kết quả cho API kèm log chi tiết từng lần thử (dùng cho đo đạc và ghi ai_attempts).</summary>
public sealed record PairCheckRun(PairCheckResult Result, IReadOnlyList<AiAttemptLog> Attempts);

/// <summary>
/// AI Lớp 2: AI chấm một cặp bài vùng xám, tự gọi công cụ tra cứu, trả JSON (v2: 3 trường; v3, v4: 4 trường; v5: 5 trường) và phải qua Self-check.
/// Sai thì gửi lỗi lại cho AI, tối đa <see cref="MaxAttempts"/> lần; vẫn sai hoặc lỗi mạng thì Success = false.
/// </summary>
/// <param name="promptVersion">Thư mục prompt trong Prompts/PairCheck/ (mặc định bản đang dùng).</param>
public sealed class AiPairChecker(AiProviderClient client, string promptVersion = PairCheckPrompt.CurrentVersion) : IPairChecker
{
    public const int MaxAttempts = 3;
    public const int MaxToolRounds = 5;
    private const int MaxLoggedResultLength = 2000;

    private static readonly Regex LineBreak = new(@"\r\n|\r|\n");
    private static readonly Regex Placeholder = new(@"\{([A-Z_]+)\}");

    private readonly PairCheckPrompt _prompt = PairCheckPrompt.Load(promptVersion);

    /// <summary>Hai tin nhắn ngắn gắn với vòng lặp, dùng chung cho mọi phiên bản prompt</summary>
    private const string RetryMessage = """
        Câu trả lời trước của bạn không qua bước kiểm tra tự động:
        {ERRORS}
        Hãy sửa các lỗi trên và trả lời lại bằng MỘT đối tượng JSON hợp lệ, đúng định dạng yêu cầu (risk_level, matched_lines, ai_explanation). Lưu ý: matched_lines là số dòng của Bài A, nằm trong khoảng 1 đến {LINES_A}.
        """;

    // Bản cho prompt có thêm dòng bài B (từ v3)
    private const string RetryMessageWithLinesB = """
        Câu trả lời trước của bạn không qua bước kiểm tra tự động:
        {ERRORS}
        Hãy sửa các lỗi trên và trả lời lại bằng MỘT đối tượng JSON hợp lệ, đúng định dạng yêu cầu (risk_level, {PERCENT_FIELD}matched_lines, matched_lines_b, ai_explanation). Lưu ý: matched_lines là số dòng của Bài A, nằm trong khoảng 1 đến {LINES_A}; matched_lines_b là số dòng của Bài B, nằm trong khoảng 1 đến {LINES_B}.
        """;

    /// <summary>Thông báo khi AI chấm medium/high nhưng chưa gọi công cụ đếm tần suất.</summary>
    private const string CountFirstMessage =
        $"Bạn chấm medium hoặc high nhưng chưa gọi {ClassFrequencyTool.ToolName} lần nào. Hãy gọi công cụ này cho các đoạn bạn dùng làm bằng chứng, "
        + "đồng thời xem lại các đoạn đó có phải thuật toán kinh điển hoặc cách viết quen thuộc không, rồi kết luận lại. Bằng chứng vẫn đứng vững thì giữ nguyên mức.";

    /// <summary>Thông báo khi AI đã dùng hết số lượt gọi công cụ cho phép.</summary>
    private const string FinalAnswerMessage =
        "Bạn đã dùng hết số lượt gọi công cụ cho phép. Không gọi thêm công cụ nào nữa. Hãy trả lời ngay, chỉ gồm đối tượng JSON.";

    public int Workers => client.Workers;

    public async Task<PairCheckResult> CheckAsync(PairCheckRequest request, CancellationToken cancellationToken = default)
    {
        var run = await RunAsync(request, null, cancellationToken);
        return run.Result with { AttemptLogs = run.Attempts };
    }

    /// <param name="classContext">Code gốc cả lớp để AI đếm tần suất; null thì lấy từ request.ClassSubmissions, không có nữa thì AI chỉ có 2 công cụ.</param>
    public async Task<PairCheckRun> RunAsync(PairCheckRequest request, ScanSessionContext? classContext = null,
        CancellationToken cancellationToken = default)
    {
        var linesA = Lines(request.CodeA);
        var linesB = Lines(request.CodeB);
        classContext ??= request.ClassSubmissions is { Count: > 0 } subs
            ? new ScanSessionContext("scan", "assignment",
                request.Language == "python" ? SourceLanguage.Python : SourceLanguage.Cpp, request.TemplateCode, subs)
            : null;
        var tools = new PairCheckTools(request, classContext);
        var nonce = Guid.NewGuid().ToString("N")[..12];
        var values = new Dictionary<string, string>
        {
            ["NONCE"] = nonce,
            ["LANGUAGE"] = request.Language,
            ["SIMILARITY"] = request.Similarity.ToString("0.##", CultureInfo.InvariantCulture),
            ["LINES_A"] = linesA.Length.ToString(),
            ["LINES_B"] = linesB.Length.ToString(),
            ["PERCENT_FIELD"] = _prompt.HasPercent ? "similarity_percent, " : "",
            ["CODE_A"] = Numbered(linesA),
            ["CODE_B"] = Numbered(linesB),
        };
        var messages = new List<ChatMessage>
        {
            ChatMessage.System(Fill(_prompt.System, values)),
            ChatMessage.User(Fill(_prompt.User, values)),
        };

        var log = new List<AiAttemptLog>();
        // Câu trả lời đúng định dạng nhưng bị trả lại một lần vì chưa đếm tần suất; dùng lại nếu các lần sau hỏng
        PairCheckResult? uncounted = null;
        // Lớp chỉ có hai bài đang so thì đếm không thêm thông tin gì
        var counted = false;
        var canCount = classContext?.Submissions.Count > 2;
        for (var attemptNo = 1; attemptNo <= MaxAttempts; attemptNo++)
        {
            var watch = Stopwatch.StartNew();
            var toolLog = new List<AiToolCallLog>();
            int promptTokens = 0, completionTokens = 0, cacheHitTokens = 0;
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
                    cacheHitTokens += completion.Usage?.CacheHitTokens ?? 0;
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
                    if (round + 1 == MaxToolRounds) messages.Add(ChatMessage.User(FinalAnswerMessage));
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or JsonException
                                           || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                var error = $"Gọi AI thất bại: {ex.Message}";
                log.Add(new AiAttemptLog(attemptNo, _prompt.Version, toolLog, raw, error,
                    promptTokens, completionTokens, watch.ElapsedMilliseconds, cacheHitTokens));
                return new PairCheckRun(KeepOrFail(uncounted, attemptNo, error), log);
            }

            var errors = SelfCheck.Validate(raw, linesA.Length, linesB.Length, _prompt.HasLinesB, _prompt.HasPercent);
            var parsed = errors.Count == 0 ? Parse(raw, request, attemptNo) : null;
            counted |= toolLog.Any(t => t.Name == ClassFrequencyTool.ToolName && !t.Result.StartsWith("LỖI"));
            if (parsed is { RiskLevel: not "low" } && canCount && !counted && uncounted == null && attemptNo < MaxAttempts
                && !(parsed.RiskLevel == "high" && CoversHalf(parsed.MatchedLinesA, linesA)))
            {
                uncounted = parsed;
                errors = [CountFirstMessage];
            }
            var errorText = errors.Count == 0 ? null : string.Join("\n", errors.Select(e => "- " + e));
            log.Add(new AiAttemptLog(attemptNo, _prompt.Version, toolLog, raw, errorText,
                promptTokens, completionTokens, watch.ElapsedMilliseconds, cacheHitTokens));

            if (errorText == null) return new PairCheckRun(parsed!, log);

            values["ERRORS"] = errorText;
            messages.Add(ChatMessage.User(Fill(_prompt.HasLinesB ? RetryMessageWithLinesB : RetryMessage, values)));
        }

        return new PairCheckRun(KeepOrFail(uncounted, MaxAttempts,
            $"Câu trả lời của AI không qua Self-check sau {MaxAttempts} lần: {log[^1].ValidationError}"), log);
    }

    // Đã qua Self-check nên cấu trúc JSON chắc chắn đúng
    private PairCheckResult Parse(string json, PairCheckRequest request, int attempts)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        // v2 chỉ có dòng bài A: dòng bài B lấy theo đoạn giống của Lớp 1
        var matchedB = _prompt.HasLinesB ? Ranges(root.GetProperty("matched_lines_b")) : request.SegmentsB;
        return new PairCheckResult(true, root.GetProperty("risk_level").GetString()!, Ranges(root.GetProperty("matched_lines")),
            matchedB, root.GetProperty("ai_explanation").GetString()!, _prompt.Version, attempts,
            SimilarityPercent: _prompt.HasPercent ? root.GetProperty("similarity_percent").GetInt32() : null);
    }

    private static List<LineRange> Ranges(JsonElement lines) => lines.EnumerateArray()
        .Select(m => new LineRange(m.GetProperty("from_line").GetInt32(), m.GetProperty("to_line").GetInt32()))
        .ToList();

    private PairCheckResult KeepOrFail(PairCheckResult? kept, int attempts, string error) =>
        kept is null ? Failed(attempts, error) : kept with { Attempts = attempts };

    private PairCheckResult Failed(int attempts, string error) =>
        new(false, "", [], [], "", _prompt.Version, attempts, error);

    // Thay mọi chỗ chèn trong một lượt: code sinh viên có chứa "{CODE_B}"... không bị thay tiếp
    private static string Fill(string template, IReadOnlyDictionary<string, string> values) =>
        Placeholder.Replace(template, m => values.TryGetValue(m.Groups[1].Value, out var value) ? value : m.Value);

    // Các dòng của bài; bỏ dòng trống cuối file do ký tự xuống dòng cuối cùng tạo ra
    private static string[] Lines(string code)
    {
        var lines = LineBreak.Split(code);
        return lines.Length > 1 && lines[^1].Length == 0 ? lines[..^1] : lines;
    }

    // Bằng chứng phủ từ nửa bài A trở lên (theo số dòng có code; dòng trống và dòng chỉ có dấu ngoặc không tính).
    // Prompt quy định chép phần lớn bài là high dù đoạn đó phổ biến trong lớp, nên không cần trả lại để đếm tần suất.
    private static bool CoversHalf(IReadOnlyList<LineRange> ranges, string[] lines)
    {
        var code = Enumerable.Range(1, lines.Length).Where(n => lines[n - 1].Trim().Length > 1).ToList();
        return code.Count > 0 && code.Count(n => ranges.Any(r => r.FromLine <= n && n <= r.ToLine)) * 2 >= code.Count;
    }

    private static string Numbered(string[] lines) =>
        string.Join("\n", lines.Select((line, i) => $"{i + 1}: {line.TrimEnd()}"));

    private static string Truncate(string text) =>
        text.Length <= MaxLoggedResultLength ? text : text[..MaxLoggedResultLength] + "...";
}
