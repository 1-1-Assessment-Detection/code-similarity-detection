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
    [property: JsonPropertyName("scan_id")] string ScanId,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("results"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    List<ScanResultDto>? Results = null,
    [property: JsonPropertyName("ai_usage"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    AiUsageSummary? AiUsage = null);

public record ScanResultDto(
    [property: JsonPropertyName("submission_id")] string SubmissionId,
    [property: JsonPropertyName("student_id")] string StudentId,
    [property: JsonPropertyName("max_similarity")] double MaxSimilarity,
    [property: JsonPropertyName("matched_with_submission_id")] string? MatchedWithSubmissionId,
    [property: JsonPropertyName("matched_lines")] List<LineRangeDto> MatchedLines,
    [property: JsonPropertyName("ai_explanation")] string AiExplanation,
    [property: JsonPropertyName("risk_level")] string RiskLevel,
    [property: JsonPropertyName("report_url")] string ReportUrl);

public record LineRangeDto(
    [property: JsonPropertyName("from_line")] int FromLine,
    [property: JsonPropertyName("to_line")] int ToLine);
