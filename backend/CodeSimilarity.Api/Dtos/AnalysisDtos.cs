using System.Text.Json.Serialization;
using CodeSimilarity.AIHarness;

namespace CodeSimilarity.Api.Dtos;

// Dòng bắt đầu từ 1, cột bắt đầu từ 0; điểm kết thúc nằm ngay sau ký tự cuối.
public record SpanDto(
    [property: JsonPropertyName("start_line")] int StartLine,
    [property: JsonPropertyName("start_column")] int StartColumn,
    [property: JsonPropertyName("end_line")] int EndLine,
    [property: JsonPropertyName("end_column")] int EndColumn);

public record AnalysisPairDto(
    [property: JsonPropertyName("submission_a")] string SubmissionA,
    [property: JsonPropertyName("submission_b")] string SubmissionB,
    [property: JsonPropertyName("similarity")] double Similarity,
    [property: JsonPropertyName("a_in_b")] double AInB,
    [property: JsonPropertyName("b_in_a")] double BInA,
    [property: JsonPropertyName("segments_a")] List<SpanDto> SegmentsA,
    [property: JsonPropertyName("segments_b")] List<SpanDto> SegmentsB,
    // ai_status: skipped (không gửi AI) | pending (đang chờ) | done | failed. risk_level, ai_explanation chỉ có khi done.
    // ai_score: % chép do AI tự chấm (0-100), để so với similarity của thuật toán; null nếu AI chưa chấm phần trăm.
    // ai_explanation ở API này là nguyên văn câu trả lời của AI (thường là chuỗi JSON).
    [property: JsonPropertyName("ai_status")] string AiStatus,
    [property: JsonPropertyName("risk_level")] string? RiskLevel,
    [property: JsonPropertyName("ai_score")] int? AiScore,
    [property: JsonPropertyName("ai_explanation")] string? AiExplanation);

public record IdenticalGroupDto(
    [property: JsonPropertyName("kind")] string Kind,
    [property: JsonPropertyName("submissions")] List<string> Submissions);

public record SkippedDto(
    [property: JsonPropertyName("submission")] string Submission,
    [property: JsonPropertyName("reason")] string Reason);

public record AnalysisResponse(
    [property: JsonPropertyName("scan_id")] string ScanId,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("language")] string Language,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("submission_count")] int SubmissionCount,
    [property: JsonPropertyName("min_similarity")] double MinSimilarity,
    [property: JsonPropertyName("pairs")] List<AnalysisPairDto> Pairs,
    [property: JsonPropertyName("identical_groups")] List<IdenticalGroupDto> IdenticalGroups,
    [property: JsonPropertyName("skipped")] List<SkippedDto> Skipped,
    [property: JsonPropertyName("warnings")] List<string> Warnings,
    [property: JsonPropertyName("ai_pending")] int AiPending,
    [property: JsonPropertyName("ai_usage"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    AiUsageSummary? AiUsage = null);

public record AnalysisListItemDto(
    [property: JsonPropertyName("scan_id")] string ScanId,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("language")] string Language,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("submission_count")] int SubmissionCount);

public record AnalysisListResponse(
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("page_size")] int PageSize,
    [property: JsonPropertyName("total")] int Total,
    [property: JsonPropertyName("items")] List<AnalysisListItemDto> Items);

public record CompareFileDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("segments")] List<SpanDto> Segments,
    // Các dòng AI chỉ ra; null nếu cặp chưa được AI chấm
    [property: JsonPropertyName("ai_lines")] List<LineRangeDto>? AiLines);

public record CompareResponse(
    [property: JsonPropertyName("similarity")] double Similarity,
    [property: JsonPropertyName("a_in_b")] double AInB,
    [property: JsonPropertyName("b_in_a")] double BInA,
    [property: JsonPropertyName("a")] CompareFileDto A,
    [property: JsonPropertyName("b")] CompareFileDto B);
