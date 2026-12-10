using CodeSimilarity.AiHarness.Models;
using CodeSimilarity.AiHarness.Normalization;
using CodeSimilarity.Core.Preprocessing;

namespace CodeSimilarity.AiHarness.Tools;

/// <summary>Implements <c>dem_tan_suat_ca_lop</c>: counts submissions containing a code snippet (at most once per submission).</summary>
public sealed class ClassFrequencyTool
{
    public const string ToolName = "dem_tan_suat_ca_lop";

    public ClassFrequencyIndex Prepare(
        ScanSessionContext session,
        FrequencyMatchMode matchMode = FrequencyMatchMode.NormalizedToken)
    {
        ValidateSession(session);
        if (!Enum.IsDefined(matchMode))
            throw new ArgumentOutOfRangeException(nameof(matchMode));

        var entries = session.Submissions
            .OrderBy(item => item.SubmissionId, StringComparer.Ordinal)
            .Select(item => new TokenizedSubmission(
                item.SubmissionId,
                SnippetNormalizer.Tokenize(item.SourceCode, session.Language, matchMode)))
            .ToArray();

        return new ClassFrequencyIndex(session.ScanId, session.AssignmentId, session.Language, matchMode, entries);
    }

    public ClassFrequencyResult Count(
        ScanSessionContext session,
        string? codeSnippet,
        FrequencyMatchMode matchMode = FrequencyMatchMode.NormalizedToken)
    {
        ValidateSession(session);
        if (!Enum.IsDefined(matchMode))
            throw new ArgumentOutOfRangeException(nameof(matchMode));
        if (string.IsNullOrWhiteSpace(codeSnippet))
            return new(session.ScanId, session.AssignmentId, session.Language, 0, session.Submissions.Count, 0.0, [], matchMode, FrequencyQueryStatus.EmptySnippet);

        return Prepare(session, matchMode).Count(codeSnippet);
    }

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

        var matches = sessions
            .Where(s => s is not null &&
                        string.Equals(s.ScanId, scanId, StringComparison.Ordinal) &&
                        string.Equals(s.AssignmentId, assignmentId, StringComparison.Ordinal) &&
                        s.Language == language)
            .ToList();

        if (matches.Count == 0)
            throw new KeyNotFoundException($"Scan session '{scanId}' for '{assignmentId}' ({language}) not found.");
        if (matches.Count > 1)
            throw new InvalidOperationException($"Multiple sessions matched '{scanId}', '{assignmentId}', '{language}'.");

        return Count(matches[0], codeSnippet, matchMode);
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
                throw new ArgumentException($"Duplicate submission ID: {submission.SubmissionId}", nameof(session));
        }
    }

    private static void ValidateLanguage(SourceLanguage language, string paramName)
    {
        if (language is not (SourceLanguage.Python or SourceLanguage.Cpp))
            throw new ArgumentOutOfRangeException(paramName, "Unsupported source language.");
    }
}

internal readonly record struct TokenizedSubmission(string SubmissionId, IReadOnlyList<string> Tokens);

/// <summary>Pre-tokenized index for repeated snippet lookups in one scan session.</summary>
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
        if (queryTokens.Count == 0) return EmptyResult(FrequencyQueryStatus.EmptySnippet);
        if (_submissions.Length == 0) return EmptyResult(FrequencyQueryStatus.EmptySubmissions);

        var prefixLengths = BuildKmpPrefixTable(queryTokens);
        var matchedIds = new List<string>();
        foreach (var submission in _submissions)
        {
            if (ContainsSubsequence(submission.Tokens, queryTokens, prefixLengths))
                matchedIds.Add(submission.SubmissionId);
        }

        var count = matchedIds.Count;
        var total = _submissions.Length;
        return new ClassFrequencyResult(
            ScanId,
            AssignmentId,
            Language,
            count,
            total,
            (double)count / total,
            matchedIds.AsReadOnly(),
            MatchMode,
            count == 0 ? FrequencyQueryStatus.NotFound : FrequencyQueryStatus.Matched);
    }

    private ClassFrequencyResult EmptyResult(FrequencyQueryStatus status) =>
        new(ScanId, AssignmentId, Language, 0, _submissions.Length, 0.0, [], MatchMode, status);

    private static int[] BuildKmpPrefixTable(IReadOnlyList<string> pattern)
    {
        var prefix = new int[pattern.Count];
        var len = 0;
        for (var i = 1; i < pattern.Count;)
        {
            if (string.Equals(pattern[i], pattern[len], StringComparison.Ordinal))
                prefix[i++] = ++len;
            else if (len > 0)
                len = prefix[len - 1];
            else
                prefix[i++] = 0;
        }

        return prefix;
    }

    // Stops on the first match so each submission contributes at most 1.
    private static bool ContainsSubsequence(IReadOnlyList<string> text, IReadOnlyList<string> pattern, int[] prefix)
    {
        if (pattern.Count > text.Count) return false;

        var ti = 0;
        var pi = 0;
        while (ti < text.Count)
        {
            if (string.Equals(text[ti], pattern[pi], StringComparison.Ordinal))
            {
                ti++;
                pi++;
                if (pi == pattern.Count) return true;
            }
            else if (pi > 0)
            {
                pi = prefix[pi - 1];
            }
            else
            {
                ti++;
            }
        }

        return false;
    }
}
