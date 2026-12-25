using System.ComponentModel;
using System.Text.Json.Serialization;
using CodeSimilarity.AIHarness;

namespace CodeSimilarity.Api.Dtos;

public static class ScanStatus
{
    public const string Processing = "processing";
    public const string Done = "done";
    public const string Failed = "failed";
}

public static class RiskLevel
{
    public const string Low = "low";
    public const string Medium = "medium";
    public const string High = "high";
}

// Response của POST /scans (202) và GET /scans/{id} khi đang xử lý.
// GET khi hoàn tất có thêm "results" và "ai_usage" (scan cũ chưa đo thì không có "ai_usage").
public record ScanResponse(
    [property: Description("Mã lượt quét"), JsonPropertyName("scan_id")] string ScanId,
    [property: Description("processing, done hoặc failed"), JsonPropertyName("status")] string Status,
    [property: Description("Kết quả từng bài nộp, chỉ có khi status là done"), JsonPropertyName("results"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    List<ScanResultDto>? Results = null,
    [property: Description("Mức dùng AI của lượt quét, có thể không có"), JsonPropertyName("ai_usage"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    AiUsageSummary? AiUsage = null);

public record ScanResultDto(
    [property: Description("Mã bài nộp"), JsonPropertyName("submission_id")] string SubmissionId,
    [property: Description("Mã sinh viên"), JsonPropertyName("student_id")] string StudentId,
    [property: Description("Độ giống cao nhất với một bài khác (0-100)"), JsonPropertyName("max_similarity")] double MaxSimilarity,
    [property: Description("Bài giống nhất, null nếu không trùng bài nào"), JsonPropertyName("matched_with_submission_id")] string? MatchedWithSubmissionId,
    [property: Description("Các khoảng dòng trùng trong bài này"), JsonPropertyName("matched_lines")] List<LineRangeDto> MatchedLines,
    [property: Description("Giải thích của AI về phần trùng"), JsonPropertyName("ai_explanation")] string AiExplanation,
    [property: Description("low, medium hoặc high"), JsonPropertyName("risk_level")] string RiskLevel,
    [property: Description("Đường dẫn báo cáo"), JsonPropertyName("report_url")] string ReportUrl);

public record LineRangeDto(
    [property: Description("Dòng bắt đầu"), JsonPropertyName("from_line")] int FromLine,
    [property: Description("Dòng kết thúc"), JsonPropertyName("to_line")] int ToLine);
