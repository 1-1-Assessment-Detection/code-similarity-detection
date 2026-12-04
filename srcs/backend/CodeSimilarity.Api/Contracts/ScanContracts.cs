using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CodeSimilarity.Api.Contracts;

// JSON names are snake_case, see the naming policy in Program.cs and docs/api/API_CONTRACT.md.

public sealed class CreateScanRequest
{
    [Required, StringLength(64)]
    public string? AssignmentId { get; init; }

    /// <summary><c>python</c> or <c>cpp</c>.</summary>
    [Required]
    public string? Language { get; init; }

    public string? TemplateCode { get; init; }

    [Required, MinLength(1)]
    public List<SubmissionRequest>? Submissions { get; init; }
}

public sealed class SubmissionRequest
{
    [Required, StringLength(64)]
    public string? SubmissionId { get; init; }

    [Required, StringLength(64)]
    public string? StudentId { get; init; }

    [Required(AllowEmptyStrings = true)]
    public string? SourceCode { get; init; }
}

public sealed record ScanAcceptedResponse(string ScanId, string Status);

public sealed record ScanStatusResponse(
    string ScanId,
    string Status,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<ScanResult>? Results = null);

public sealed record ScanResult(
    string SubmissionId,
    string StudentId,
    decimal MaxSimilarity,
    string MatchedWithSubmissionId,
    IReadOnlyList<LineRange> MatchedLines,
    string? AiExplanation,
    string? RiskLevel,
    string? ReportUrl);

/// <summary>1-based, inclusive.</summary>
public sealed record LineRange(int FromLine, int ToLine);
