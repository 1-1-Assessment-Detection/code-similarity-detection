namespace CodeSimilarity.Api.Data.Entities;

public class Scan
{
    public Guid Id { get; set; }
    public required string PublicId { get; set; }
    public ScanSource Source { get; set; }
    public string? AssignmentId { get; set; }
    public ScanLanguage Language { get; set; }
    public string? TemplateCode { get; set; }
    public ScanStatus Status { get; set; }
    public string? ErrorMessage { get; set; }
    public string? PipelineConfig { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }

    public ICollection<Submission> Submissions { get; } = new List<Submission>();
    public ICollection<PairMatch> PairMatches { get; } = new List<PairMatch>();
}
