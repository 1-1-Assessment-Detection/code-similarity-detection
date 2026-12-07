using CodeSimilarity.Core.Preprocessing;

namespace CodeSimilarity.AiHarness.Models;

/// <summary>Normalization strategy used when matching a code snippet against class submissions.</summary>
public enum FrequencyMatchMode
{
    /// <summary>Removes comments and formatting differences while keeping identifiers intact.</summary>
    NormalizedToken = 0,

    /// <summary>Additionally replaces non-keyword identifiers with a canonical placeholder.</summary>
    NormalizedIdentifier = 1
}

/// <summary>Outcome classification of a <c>dem_tan_suat_ca_lop</c> lookup.</summary>
public enum FrequencyQueryStatus
{
    Matched = 0,
    NotFound = 1,
    EmptySnippet = 2,
    EmptySubmissions = 3
}

/// <summary>Document-frequency output returned by <c>dem_tan_suat_ca_lop</c>.</summary>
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
