namespace CodeSimilarity.Api.Models;

// Bảng ai_attempts: log từng lần gọi AI cho một cặp
public class AiAttempt
{
    public Guid Id { get; set; }
    public Guid PairMatchId { get; set; }
    public string PromptVersion { get; set; } = "";
    public int AttemptNo { get; set; }
    public string? ToolCalls { get; set; }               // jsonb
    public string? RawResponse { get; set; }
    public string? ValidationError { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public int? LatencyMs { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public PairMatch? PairMatch { get; set; }
}
