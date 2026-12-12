using System.Text.Json.Serialization;

namespace CodeSimilarity.Api.Dtos;

// POST /api/v1/similarity/scans
public record CreateScanRequest(
    [property: JsonPropertyName("assignment_id")] string AssignmentId,
    [property: JsonPropertyName("language")] string Language,
    [property: JsonPropertyName("template_code")] string? TemplateCode,
    [property: JsonPropertyName("submissions")] List<SubmissionDto> Submissions);

public record SubmissionDto(
    [property: JsonPropertyName("submission_id")] string SubmissionId,
    [property: JsonPropertyName("student_id")] string StudentId,
    [property: JsonPropertyName("source_code")] string SourceCode);
