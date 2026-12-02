namespace CodeSimilarity.Api.Data.Entities;

public class PairMatch
{
    public Guid Id { get; set; }
    public Guid ScanId { get; set; }

    /// <summary>Must be smaller than <see cref="SubmissionBId"/> so that each pair is stored once.</summary>
    public Guid SubmissionAId { get; set; }

    public Guid SubmissionBId { get; set; }
    public decimal Layer1Score { get; set; }
    public List<MatchSegment> Segments { get; set; } = [];
    public AiStatus AiStatus { get; set; }
    public RiskLevel? RiskLevel { get; set; }
    public string? AiExplanation { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Scan Scan { get; set; } = null!;
    public Submission SubmissionA { get; set; } = null!;
    public Submission SubmissionB { get; set; } = null!;
    public ICollection<AiAttempt> AiAttempts { get; } = new List<AiAttempt>();
}
