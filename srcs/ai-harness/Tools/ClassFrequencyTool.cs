using CodeSimilarity.AiHarness.Models;
using CodeSimilarity.AiHarness.Normalization;
using CodeSimilarity.Core.Preprocessing;

namespace CodeSimilarity.AiHarness.Tools;

/// <summary>
/// Implements <c>dem_tan_suat_ca_lop(doan_code)</c>: counts how many submissions in one scan
/// session contain a target code snippet. Each submission is counted at most once.
/// </summary>
public sealed class ClassFrequencyTool
{
    public const string ToolName = "dem_tan_suat_ca_lop";

    /// <summary>
    /// Pre-tokenizes all submissions in a scan session once so repeated snippet lookups
    /// do not re-lex the entire class.
    /// </summary>
    public ClassFrequencyIndex Prepare(
        ScanSessionContext session,
        FrequencyMatchMode matchMode = FrequencyMatchMode.NormalizedToken)
    {
        ValidateSession(session);
        ValidateMatchMode(matchMode);

        var entries = session.Submissions
            .OrderBy(submission => submission.SubmissionId, StringComparer.Ordinal)
            .Select(submission => new TokenizedSubmission(
                submission.SubmissionId,
                SnippetNormalizer.Tokenize(submission.SourceCode, session.Language, matchMode)))
            .ToArray();

        return new ClassFrequencyIndex(
            session.ScanId,
            session.AssignmentId,
            session.Language,
            matchMode,
            entries);
    }

    /// <summary>Counts matching submissions inside a single scoped scan session.</summary>
    public ClassFrequencyResult Count(
        ScanSessionContext session,
        string? codeSnippet,
        FrequencyMatchMode matchMode = FrequencyMatchMode.NormalizedToken)
    {
        ValidateSession(session);
        ValidateMatchMode(matchMode);

        // Short-circuit empty queries or empty classes before tokenizing all submissions.
        var queryTokens = SnippetNormalizer.Tokenize(codeSnippet, session.Language, matchMode);
        if (queryTokens.Count == 0)
        {
            return ClassFrequencyIndex.CreateEmptyResult(
                session.ScanId, session.AssignmentId, session.Language,
                session.Submissions.Count, matchMode, FrequencyQueryStatus.EmptySnippet);
        }

        if (session.Submissions.Count == 0)
        {
            return ClassFrequencyIndex.CreateEmptyResult(
                session.ScanId, session.AssignmentId, session.Language,
                0, matchMode, FrequencyQueryStatus.EmptySubmissions);
        }

        return Prepare(session, matchMode).CountTokens(queryTokens);
    }

    /// <summary>
    /// Selects a single session by exact <paramref name="scanId"/>, <paramref name="assignmentId"/>,
    /// and <paramref name="language"/> before counting so unrelated sessions never mix.
    /// </summary>
    public ClassFrequencyResult CountForSession(
        IEnumerable<ScanSessionContext> sessions,
        string scanId,
        string assignmentId,
        SourceLanguage language,
        string? codeSnippet,
        FrequencyMatchMode matchMode = FrequencyMatchMode.NormalizedToken)
    {
        ArgumentNullException.ThrowIfNull(sessions);
        ArgumentException.ThrowIfNullOrWhiteSpace(scanId);
        ArgumentException.ThrowIfNullOrWhiteSpace(assignmentId);
        ValidateLanguage(language, nameof(language));
        ValidateMatchMode(matchMode);

        var matchingSessions = sessions
            .Where(session => session is not null &&
                              string.Equals(session.ScanId, scanId, StringComparison.Ordinal) &&
                              string.Equals(session.AssignmentId, assignmentId, StringComparison.Ordinal) &&
                              session.Language == language)
            .ToList();

        if (matchingSessions.Count == 0)
        {
            throw new KeyNotFoundException(
                $"Scan session '{scanId}' for assignment '{assignmentId}' ({language}) was not found.");
        }

        if (matchingSessions.Count > 1)
        {
            throw new InvalidOperationException(
                $"Multiple scan sessions matched scan '{scanId}', assignment '{assignmentId}', and language '{language}'.");
        }

        return Count(matchingSessions[0], codeSnippet, matchMode);
    }

    private static void ValidateSession(ScanSessionContext session)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrWhiteSpace(session.ScanId);
        ArgumentException.ThrowIfNullOrWhiteSpace(session.AssignmentId);
        ValidateLanguage(session.Language, nameof(session));
        ArgumentNullException.ThrowIfNull(session.Submissions);

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var submission in session.Submissions)
        {
            ArgumentNullException.ThrowIfNull(submission);
            ArgumentException.ThrowIfNullOrWhiteSpace(submission.SubmissionId);
            ArgumentNullException.ThrowIfNull(submission.SourceCode);

            if (!seenIds.Add(submission.SubmissionId))
            {
                throw new ArgumentException($"Duplicate submission ID in session: {submission.SubmissionId}", nameof(session));
            }
        }
    }

    private static void ValidateLanguage(SourceLanguage language, string paramName)
    {
        if (language is not (SourceLanguage.Python or SourceLanguage.Cpp))
        {
            throw new ArgumentOutOfRangeException(paramName, "Unsupported source language.");
        }
    }

    private static void ValidateMatchMode(FrequencyMatchMode matchMode)
    {
        if (!Enum.IsDefined(matchMode))
        {
            throw new ArgumentOutOfRangeException(nameof(matchMode));
        }
    }
}

internal readonly record struct TokenizedSubmission(string SubmissionId, IReadOnlyList<string> Tokens);

/// <summary>Pre-tokenized index for a single scan session supporting fast repeated lookups.</summary>
public sealed class ClassFrequencyIndex
{
    private readonly TokenizedSubmission[] _submissions;

    internal ClassFrequencyIndex(
        string scanId,
        string assignmentId,
        SourceLanguage language,
        FrequencyMatchMode matchMode,
        TokenizedSubmission[] submissions)
    {
        ScanId = scanId;
        AssignmentId = assignmentId;
        Language = language;
        MatchMode = matchMode;
        _submissions = submissions;
    }

    public string ScanId { get; }
    public string AssignmentId { get; }
    public SourceLanguage Language { get; }
    public FrequencyMatchMode MatchMode { get; }
    public int TotalSubmissionCount => _submissions.Length;

    public ClassFrequencyResult Count(string? codeSnippet)
    {
        var queryTokens = SnippetNormalizer.Tokenize(codeSnippet, Language, MatchMode);
        if (queryTokens.Count == 0)
        {
            return CreateEmptyResult(
                ScanId, AssignmentId, Language, _submissions.Length, MatchMode, FrequencyQueryStatus.EmptySnippet);
        }

        if (_submissions.Length == 0)
        {
            return CreateEmptyResult(
                ScanId, AssignmentId, Language, 0, MatchMode, FrequencyQueryStatus.EmptySubmissions);
        }

        return CountTokens(queryTokens);
    }

    internal ClassFrequencyResult CountTokens(IReadOnlyList<string> queryTokens)
    {
        var prefixLengths = BuildKmpPrefixTable(queryTokens);
        var matchedIds = new List<string>();

        foreach (var submission in _submissions)
        {
            if (ContainsSubsequence(submission.Tokens, queryTokens, prefixLengths))
            {
                matchedIds.Add(submission.SubmissionId);
            }
        }

        var matchCount = matchedIds.Count;
        var total = _submissions.Length;
        return new ClassFrequencyResult(
            ScanId,
            AssignmentId,
            Language,
            MatchingSubmissionCount: matchCount,
            TotalSubmissionCount: total,
            FrequencyRatio: (double)matchCount / total,
            MatchedSubmissionIds: matchedIds.AsReadOnly(),
            MatchMode: MatchMode,
            Status: matchCount == 0 ? FrequencyQueryStatus.NotFound : FrequencyQueryStatus.Matched);
    }

    internal static ClassFrequencyResult CreateEmptyResult(
        string scanId,
        string assignmentId,
        SourceLanguage language,
        int total,
        FrequencyMatchMode matchMode,
        FrequencyQueryStatus status) =>
        new(scanId, assignmentId, language, 0, total, 0.0, [], matchMode, status);

    private static int[] BuildKmpPrefixTable(IReadOnlyList<string> pattern)
    {
        var prefixLengths = new int[pattern.Count];
        var matchedLength = 0;

        for (var index = 1; index < pattern.Count;)
        {
            if (string.Equals(pattern[index], pattern[matchedLength], StringComparison.Ordinal))
            {
                prefixLengths[index++] = ++matchedLength;
            }
            else if (matchedLength > 0)
            {
                matchedLength = prefixLengths[matchedLength - 1];
            }
            else
            {
                prefixLengths[index++] = 0;
            }
        }

        return prefixLengths;
    }

    // Stops on the first match so each submission contributes at most 1 to the class frequency.
    private static bool ContainsSubsequence(
        IReadOnlyList<string> textTokens,
        IReadOnlyList<string> patternTokens,
        int[] prefixLengths)
    {
        if (patternTokens.Count == 0 || patternTokens.Count > textTokens.Count)
        {
            return false;
        }

        var textIndex = 0;
        var patternIndex = 0;
        while (textIndex < textTokens.Count)
        {
            if (string.Equals(textTokens[textIndex], patternTokens[patternIndex], StringComparison.Ordinal))
            {
                textIndex++;
                patternIndex++;
                if (patternIndex == patternTokens.Count)
                {
                    return true;
                }
            }
            else if (patternIndex > 0)
            {
                // Fall back to the longest matching prefix without re-scanning textTokens.
                patternIndex = prefixLengths[patternIndex - 1];
            }
            else
            {
                textIndex++;
            }
        }

        return false;
    }
}
