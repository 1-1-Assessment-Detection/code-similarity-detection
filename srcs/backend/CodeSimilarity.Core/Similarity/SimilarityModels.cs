using CodeSimilarity.Core.Preprocessing;

namespace CodeSimilarity.Core.Similarity;

public sealed record Submission(string SubmissionId, string SourceCode);

/// <summary>One-based lines and UTF-16 columns in the original source, with an exclusive end.</summary>
public readonly record struct SourceRange(int FromLine, int FromColumn, int ToLine, int ToColumn);

public sealed record MatchedRegion(SourceRange SubmissionA, SourceRange SubmissionB);

public sealed record PairMatch(
    string SubmissionIdA,
    string SubmissionIdB,
    double SimilarityScore,
    IReadOnlyList<MatchedRegion> MatchedRegions);

public interface ISimilarityDetector
{
    /// <summary>Compares each distinct pair from a single exercise after masking its template.</summary>
    IReadOnlyList<PairMatch> Detect(SourceLanguage language, string templateCode, IReadOnlyList<Submission> submissions);
}
