namespace CodeSimilarity.Api.Data.Entities;

public class AiAttempt
{
    public Guid Id { get; set; }
    public Guid PairMatchId { get; set; }
    public required string PromptVersion { get; set; }
    public int AttemptNo { get; set; }
    public string? ToolCalls { get; set; }
    public string? RawResponse { get; set; }
    public string? ValidationError { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public int? LatencyMs { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public PairMatch PairMatch { get; set; } = null!;
}
