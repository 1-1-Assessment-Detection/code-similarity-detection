namespace CodeSimilarity.Api.Contracts;

// Responses of the internal API used by the Nhóm 1.1 web interface (/api/v1/web).
// Not part of the contract with Nhóm 1.2; JSON names are snake_case like the rest of the API.

public sealed record WebScanSummary(
    string ScanId,
    string? AssignmentId,
    string Language,
    string Source,
    string Status,
    string? ErrorMessage,
    int SubmissionCount,
    int PairCount,
    decimal? MaxSimilarity,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt);

public sealed record WebScanDetail(
    WebScanSummary Scan,
    IReadOnlyList<WebSubmission> Submissions,
    IReadOnlyList<WebPair> Pairs);

public sealed record WebSubmission(string SubmissionId, string StudentId, int LineCount);

/// <summary>
/// Only pairs with a positive similarity are stored. The detail returns the highest <c>pair_limit</c> of them,
/// sorted by similarity descending; <see cref="WebScanSummary.PairCount"/> is the total.
/// </summary>
public sealed record WebPair(
    Guid PairId,
    string SubmissionAId,
    string SubmissionBId,
    decimal Similarity,
    string AiStatus,
    string? RiskLevel);

public sealed record WebPairDetail(
    Guid PairId,
    string ScanId,
    string Language,
    decimal Similarity,
    string AiStatus,
    string? RiskLevel,
    string? AiExplanation,
    WebSubmissionSource SubmissionA,
    WebSubmissionSource SubmissionB,
    IReadOnlyList<WebSegment> Segments);

public sealed record WebSubmissionSource(string SubmissionId, string StudentId, int LineCount, string SourceCode);

/// <summary>Matching line ranges of the two submissions, 1-based and inclusive.</summary>
public sealed record WebSegment(int AFrom, int ATo, int BFrom, int BTo);
