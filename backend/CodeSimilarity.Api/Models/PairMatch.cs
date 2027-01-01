namespace CodeSimilarity.Api.Models;

// Bảng pair_matches: kết quả so khớp một cặp bài nộp
public class PairMatch
{
    public Guid Id { get; set; }
    public Guid ScanId { get; set; }
    public Guid SubmissionAId { get; set; }
    public Guid SubmissionBId { get; set; }
    public decimal Layer1Score { get; set; }
    public string Segments { get; set; } = "[]";         // jsonb, danh sách đoạn trùng
    public AiStatus AiStatus { get; set; } = AiStatus.Skipped;
    public RiskLevel? RiskLevel { get; set; }
    public int? AiScore { get; set; }                     // % chép do AI tự chấm (0-100), null nếu AI chưa chấm
    public string? AiExplanation { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Scan? Scan { get; set; }
    public Submission? SubmissionA { get; set; }
    public Submission? SubmissionB { get; set; }
    public List<AiAttempt> AiAttempts { get; set; } = [];
}
