namespace CodeSimilarity.Api.Data.Entities;

public class Submission
{
    public Guid Id { get; set; }
    public Guid ScanId { get; set; }
    public required string ExternalId { get; set; }
    public required string StudentId { get; set; }
    public required string SourceCode { get; set; }
    public int LineCount { get; set; }
    public bool ParseFailed { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Scan Scan { get; set; } = null!;
}
