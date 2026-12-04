using CodeSimilarity.Api.Contracts;
using CodeSimilarity.Api.Data.Entities;

namespace CodeSimilarity.Api.Scanning;

public static class ScanResultBuilder
{
    /// <summary>
    /// One result per submission that has at least one stored match, describing its highest scoring pair.
    /// Both submissions of every match must be loaded.
    /// </summary>
    public static IReadOnlyList<ScanResult> Build(IEnumerable<PairMatch> matches) => matches
        .SelectMany(match => new[]
        {
            new Side(match, match.SubmissionA, match.SubmissionB, IsA: true),
            new Side(match, match.SubmissionB, match.SubmissionA, IsA: false)
        })
        .GroupBy(side => side.Own.ExternalId, StringComparer.Ordinal)
        .Select(group => group
            .OrderByDescending(side => side.Match.Layer1Score)
            .ThenBy(side => side.Other.ExternalId, StringComparer.Ordinal)
            .First())
        .OrderByDescending(side => side.Match.Layer1Score)
        .ThenBy(side => side.Own.ExternalId, StringComparer.Ordinal)
        .Select(side => new ScanResult(
            side.Own.ExternalId,
            side.Own.StudentId,
            side.Match.Layer1Score,
            side.Other.ExternalId,
            MergeLines(side.Match.Segments.Select(segment => side.IsA
                ? new LineRange(segment.AFrom, segment.ATo)
                : new LineRange(segment.BFrom, segment.BTo))),
            side.Match.AiExplanation,
            side.Match.RiskLevel?.ToString().ToLowerInvariant(),
            ReportUrl: null))
        .ToList();

    private static List<LineRange> MergeLines(IEnumerable<LineRange> ranges)
    {
        var merged = new List<LineRange>();
        foreach (var range in ranges.OrderBy(x => x.FromLine).ThenBy(x => x.ToLine))
        {
            if (merged.Count > 0 && range.FromLine <= merged[^1].ToLine + 1)
            {
                merged[^1] = merged[^1] with { ToLine = Math.Max(merged[^1].ToLine, range.ToLine) };
            }
            else
            {
                merged.Add(range);
            }
        }

        return merged;
    }

    private sealed record Side(PairMatch Match, Submission Own, Submission Other, bool IsA);
}
