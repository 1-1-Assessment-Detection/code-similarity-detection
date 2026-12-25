namespace CodeSimilarity.Api.Models;

// Bảng scans
public class Scan
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }                    // user_id: chủ lượt quét, null = không đăng nhập
    public Guid? ApiKeyId { get; set; }                  // api_key_id: khóa đã tạo lượt quét, null = khóa cấu hình cũ
    public string PublicId { get; set; } = "";          // public_id, ví dụ scan_2026_001
    public ScanSource Source { get; set; }
    public string? AssignmentId { get; set; }
    public ScanLanguage Language { get; set; }
    public string? TemplateCode { get; set; }
    public ScanStatus Status { get; set; } = ScanStatus.Queued;
    public string? ErrorMessage { get; set; }
    public string? PipelineConfig { get; set; }          // jsonb
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }

    public List<Submission> Submissions { get; set; } = [];
    public List<PairMatch> PairMatches { get; set; } = [];
}
