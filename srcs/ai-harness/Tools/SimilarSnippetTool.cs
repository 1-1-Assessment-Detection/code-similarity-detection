using CodeSimilarity.Core.Similarity;

namespace CodeSimilarity.AiHarness.Tools;

public sealed record SourceSnippet(string SubmissionId, SourceRange Range, string Text);
public sealed record SnippetPair(SourceSnippet A, SourceSnippet B);

public static class SimilarSnippetTool
{
    public const string ToolName = "xem_doan_giong";

    public static IReadOnlyList<SnippetPair> Read(Submission a, Submission b, PairMatch match)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        ArgumentNullException.ThrowIfNull(match);
        ArgumentException.ThrowIfNullOrWhiteSpace(a.SubmissionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(b.SubmissionId);
        ArgumentNullException.ThrowIfNull(match.MatchedRegions);
        bool forward = match.SubmissionIdA == a.SubmissionId && match.SubmissionIdB == b.SubmissionId;
        bool reversed = match.SubmissionIdA == b.SubmissionId && match.SubmissionIdB == a.SubmissionId;
        if (a.SubmissionId == b.SubmissionId || !(forward || reversed))
            throw new ArgumentException("The match must identify the two distinct requested submissions.", nameof(match));

        var first = new IndexedSource(a);
        var second = new IndexedSource(b);
        return match.MatchedRegions.Select(region => new SnippetPair(
            first.Extract(forward ? region.SubmissionA : region.SubmissionB),
            second.Extract(forward ? region.SubmissionB : region.SubmissionA))).ToArray();
    }

    private sealed class IndexedSource
    {
        private readonly Submission submission;
        private readonly List<(int Start, int Length)> lines = [];

        public IndexedSource(Submission submission)
        {
            this.submission = submission;
            string text = submission.SourceCode;
            ArgumentNullException.ThrowIfNull(text);
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] is not ('\r' or '\n')) continue;
                lines.Add((start, i - start));
                if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                start = i + 1;
            }
            lines.Add((start, text.Length - start));
        }

        public SourceSnippet Extract(SourceRange range)
        {
            int start = Offset(range.FromLine, range.FromColumn);
            int end = Offset(range.ToLine, range.ToColumn);
            if (end <= start)
                throw new ArgumentException("A matched range must contain source text.", nameof(range));
            return new(submission.SubmissionId, range, submission.SourceCode[start..end]);
        }

        private int Offset(int line, int column)
        {
            if (line < 1 || line > lines.Count)
                throw new ArgumentOutOfRangeException(nameof(line));
            var entry = lines[line - 1];
            if (column < 1 || column - 1 > entry.Length)
                throw new ArgumentOutOfRangeException(nameof(column));
            return entry.Start + (column - 1);
        }
    }
}
