using CodeSimilarity.Core.Fingerprinting;
using CodeSimilarity.Core.Normalization;

namespace CodeSimilarity.Core.Similarity;

internal static class PairMatcher
{
    public static PairMatch Compare(PreparedSubmission first, PreparedSubmission second)
    {
        var runs = FindRuns(first, second);
        var selected = SelectNonOverlapping(runs, first.Tokens.Length, second.Tokens.Length);
        var matchedCount = selected.Sum(run => run.Length);
        var totalCount = (long)first.Tokens.Length + second.Tokens.Length;
        var score = totalCount == 0 ? 0 : 200.0 * matchedCount / totalCount;
        var regions = selected.OrderBy(run => run.StartA).Select(run => new MatchedRegion(
            GetRange(first, run.StartA, run.Length), GetRange(second, run.StartB, run.Length)))
            .ToList().AsReadOnly();
        return new PairMatch(first.Id, second.Id, score, regions);
    }

    private static SourceRange GetRange(PreparedSubmission submission, int start, int length)
    {
        var temporaryStart = submission.Tokens[start].StartOffset;
        var temporaryEnd = submission.Tokens[start + length - 1].EndOffset;
        var (fromLine, fromColumn) = submission.Original.ToPosition(submission.Offsets.ToOriginal(temporaryStart));
        // The exclusive endpoint belongs to the last matched code unit, even if later trivia was removed.
        var (toLine, toColumn) = submission.Original.ToPosition(submission.Offsets.ToOriginal(temporaryEnd - 1) + 1);
        return new SourceRange(fromLine, fromColumn, toLine, toColumn);
    }

    private static List<TokenMatch> FindRuns(PreparedSubmission first, PreparedSubmission second)
    {
        var runs = new List<TokenMatch>();
        var coveredUntil = new Dictionary<int, int>();
        foreach (var left in first.Fingerprints)
        {
            foreach (var right in second.FingerprintsByKey[left.Key])
            {
                var diagonal = left.Position - right.Position;
                if (coveredUntil.TryGetValue(diagonal, out var end) && left.Position + left.Key.Length <= end)
                {
                    continue;
                }

                if (VerifyGram(first.Tokens, second.Tokens, left, right))
                {
                    var run = ExtendMatch(first.Tokens, second.Tokens, left, right);
                    coveredUntil[diagonal] = run.StartA + run.Length;
                    runs.Add(run);
                }
            }
        }

        return runs;
    }

    private static bool VerifyGram(NormalizedToken[] tokensA, NormalizedToken[] tokensB, Fingerprint left, Fingerprint right)
    {
        for (var index = 0; index < left.Key.Length; index++)
        {
            if (tokensA[left.Position + index].Value != tokensB[right.Position + index].Value)
            {
                return false;
            }
        }

        return true;
    }

    private static TokenMatch ExtendMatch(NormalizedToken[] tokensA, NormalizedToken[] tokensB, Fingerprint left, Fingerprint right)
    {
        var startA = left.Position;
        var startB = right.Position;
        while (startA > left.Segment.Start && startB > right.Segment.Start && tokensA[startA - 1].Value == tokensB[startB - 1].Value)
        {
            startA--;
            startB--;
        }

        var endA = left.Position + left.Key.Length;
        var endB = right.Position + right.Key.Length;
        while (endA < left.Segment.End && endB < right.Segment.End && tokensA[endA].Value == tokensB[endB].Value)
        {
            endA++;
            endB++;
        }

        return new TokenMatch(startA, startB, endA - startA);
    }

    private static List<TokenMatch> SelectNonOverlapping(List<TokenMatch> runs, int lengthA, int lengthB)
    {
        var selected = new List<TokenMatch>();
        var usedA = new bool[lengthA];
        var usedB = new bool[lengthB];
        foreach (var run in runs.OrderByDescending(run => run.Length).ThenBy(run => run.StartA).ThenBy(run => run.StartB))
        {
            var minimum = Math.Min(Winnowing.GramSize, run.Length);
            var start = 0;
            while (start < run.Length)
            {
                if (usedA[run.StartA + start] || usedB[run.StartB + start])
                {
                    start++;
                    continue;
                }

                var end = start + 1;
                while (end < run.Length && !usedA[run.StartA + end] && !usedB[run.StartB + end])
                {
                    end++;
                }

                if (end - start >= minimum)
                {
                    usedA.AsSpan(run.StartA + start, end - start).Fill(true);
                    usedB.AsSpan(run.StartB + start, end - start).Fill(true);
                    selected.Add(new TokenMatch(run.StartA + start, run.StartB + start, end - start));
                }

                start = end;
            }
        }

        return selected;
    }

    private readonly record struct TokenMatch(int StartA, int StartB, int Length);
}
