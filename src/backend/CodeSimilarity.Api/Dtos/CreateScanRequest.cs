using System.ComponentModel;
using System.Text.Json.Serialization;

namespace CodeSimilarity.Api.Dtos;

// POST /api/v1/similarity/scans
public record CreateScanRequest(
    [property: Description("Mã bài tập"), JsonPropertyName("assignment_id")] string AssignmentId,
    [property: Description("python hoặc cpp"), JsonPropertyName("language")] string Language,
    [property: Description("Phần khung dùng chung, được loại khỏi kết quả so sánh"), JsonPropertyName("template_code")] string? TemplateCode,
    [property: Description("Danh sách bài nộp, không được rỗng. Cần ít nhất 2 bài để có cặp so sánh"), JsonPropertyName("submissions")] List<SubmissionDto> Submissions);

public record SubmissionDto(
    [property: Description("Mã bài nộp, không trùng trong cùng một yêu cầu"), JsonPropertyName("submission_id")] string SubmissionId,
    [property: Description("Mã sinh viên"), JsonPropertyName("student_id")] string StudentId,
    [property: Description("Mã nguồn của bài nộp"), JsonPropertyName("source_code")] string SourceCode);
