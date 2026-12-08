using CodeSimilarity.Core.Preprocessing;

namespace CodeSimilarity.AiHarness.Models;

public enum FrequencyMatchMode
{
    NormalizedToken = 0,
    NormalizedIdentifier = 1
}

public enum FrequencyQueryStatus
{
    Matched = 0,
    NotFound = 1,
    EmptySnippet = 2,
    EmptySubmissions = 3
}

public sealed record ClassFrequencyResult(
    string ScanId,
    string AssignmentId,
    SourceLanguage Language,
    int MatchingSubmissionCount,
    int TotalSubmissionCount,
    double FrequencyRatio,
    IReadOnlyList<string> MatchedSubmissionIds,
    FrequencyMatchMode MatchMode,
    FrequencyQueryStatus Status);
