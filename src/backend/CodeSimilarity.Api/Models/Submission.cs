namespace CodeSimilarity.Api.Models;

// Bảng submissions
public class Submission
{
    public Guid Id { get; set; }
    public Guid ScanId { get; set; }
    public string ExternalId { get; set; } = "";         // submission_id do nhóm 1.2 gửi
    public string StudentId { get; set; } = "";
    public string SourceCode { get; set; } = "";
    public int LineCount { get; set; }
    public bool ParseFailed { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Scan? Scan { get; set; }
}
