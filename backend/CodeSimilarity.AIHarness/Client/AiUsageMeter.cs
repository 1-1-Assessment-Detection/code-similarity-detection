using System.ComponentModel;
using System.Text.Json.Serialization;

namespace CodeSimilarity.AIHarness;

/// <summary>Tổng mức dùng AI của một lượt quét.</summary>
/// <param name="RequestCount">Số lượt gửi request đến DeepSeek, tính cả lượt lỗi.</param>
/// <param name="DurationMs">Tổng thời gian của từng request cộng lại (các request chạy song song vẫn cộng đủ).</param>
public sealed record AiUsageSummary(
    [property: JsonPropertyName("request_count"), Description("Số lần gọi AI")] int RequestCount,
    [property: JsonPropertyName("prompt_tokens"), Description("Token gửi lên AI")] int PromptTokens,
    [property: JsonPropertyName("completion_tokens"), Description("Token AI trả về")] int CompletionTokens,
    [property: JsonPropertyName("duration_ms"), Description("Tổng thời gian gọi AI (mili giây)")] long DurationMs)
{
    [JsonPropertyName("total_tokens"), Description("Tổng token: gửi lên cộng trả về")] public int TotalTokens => PromptTokens + CompletionTokens;
}

/// <summary>
/// Đo số request, token và thời gian gọi AI. Gọi <see cref="Start"/> trước công việc cần đo,
/// mọi request DeepSeek phát sinh trong luồng async đó (kể cả chạy song song) được cộng vào đây.
/// </summary>
public sealed class AiUsageMeter : IDisposable
{
    private static readonly AsyncLocal<AiUsageMeter?> Current = new();

    private readonly AiUsageMeter? _previous;
    private readonly Lock _lock = new();
    private int _requests, _promptTokens, _completionTokens;
    private TimeSpan _duration;

    private AiUsageMeter(AiUsageMeter? previous) => _previous = previous;

    public static AiUsageMeter Start() => Current.Value = new AiUsageMeter(Current.Value);

    public AiUsageSummary Summary
    {
        get
        {
            lock (_lock)
                return new AiUsageSummary(_requests, _promptTokens, _completionTokens, (long)_duration.TotalMilliseconds);
        }
    }

    /// <summary>Ghi nhận một request đã gửi. <paramref name="usage"/> null nếu request lỗi hoặc API không trả số token.</summary>
    internal static void Record(Usage? usage, TimeSpan elapsed)
    {
        if (Current.Value is not { } meter) return;
        lock (meter._lock)
        {
            meter._requests++;
            meter._promptTokens += usage?.PromptTokens ?? 0;
            meter._completionTokens += usage?.CompletionTokens ?? 0;
            meter._duration += elapsed;
        }
    }

    public void Dispose() => Current.Value = _previous;
}
