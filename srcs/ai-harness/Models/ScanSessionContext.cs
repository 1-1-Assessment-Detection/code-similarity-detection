using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;

namespace CodeSimilarity.AiHarness.Models;

/// <summary>Scoped input context for a single scan session and assignment.</summary>
public sealed record ScanSessionContext(
    string ScanId,
    string AssignmentId,
    SourceLanguage Language,
    string? TemplateCode,
    IReadOnlyList<Submission> Submissions);
