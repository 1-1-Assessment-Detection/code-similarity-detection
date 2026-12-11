using System.Text;
using CodeSimilarity.Core.Preprocessing;
using TreeSitter;

namespace CodeSimilarity.Core.Normalization;

internal sealed record FormattedSource(string Text, SourceOffsetMap Offsets);

// A new shift is needed only when the number of discarded UTF-16 code units changes.
internal sealed class SourceOffsetMap((int TempStart, int Removed)[] shifts)
{
    public int ToOriginal(int temporaryOffset)
    {
        var lower = 0;
        var upper = shifts.Length;
        while (lower < upper)
        {
            var middle = lower + (upper - lower) / 2;
            if (shifts[middle].TempStart <= temporaryOffset)
            {
                lower = middle + 1;
            }
            else
            {
                upper = middle;
            }
        }

        return lower == 0 ? temporaryOffset : temporaryOffset + shifts[lower - 1].Removed;
    }
}

internal static class SourceFormatting
{
    public static FormattedSource Normalize(string source, Node root, SourceLanguage language)
    {
        // Recovery regions and explicit line splices can give whitespace a syntactic meaning.
        if (root.HasError || source.Contains("\\\n", StringComparison.Ordinal) || source.Contains("\\\r", StringComparison.Ordinal))
        {
            return new FormattedSource(source, new SourceOffsetMap([]));
        }

        var text = new StringBuilder(source.Length);
        var shifts = new List<(int TempStart, int Removed)>();
        var originalEnd = 0;
        var pending = new Stack<Node>();
        pending.Push(root);
        while (pending.TryPop(out var node))
        {
            var type = node.Type;
            // Whitespace within these nodes is part of their original spelling.
            if (type is not ("comment" or "string" or "string_literal" or "raw_string_literal" or "char_literal") && node.Children.Any())
            {
                foreach (var child in node.Children.Reverse())
                {
                    pending.Push(child);
                }

                continue;
            }

            var start = node.StartIndex;
            var end = node.EndIndex;
            if (end <= start || start < originalEnd)
            {
                continue;
            }

            AppendTrivia(originalEnd, start);
            var spelling = source.AsSpan(start, end - start);
            if (language == SourceLanguage.Cpp && type.StartsWith('#') && spelling.StartsWith("#", StringComparison.Ordinal) &&
                spelling[1..].TrimStart(" \t").SequenceEqual(type.AsSpan(1)))
            {
                // The spacing between '#' and a parsed directive name is presentation only.
                Copy(start, start + 1);
                Copy(end - type.Length + 1, end);
            }
            else
            {
                Copy(start, end);
            }

            originalEnd = end;
        }

        AppendTrivia(originalEnd, source.Length);
        return new FormattedSource(text.ToString(), new SourceOffsetMap(shifts.ToArray()));

        void AppendTrivia(int start, int end)
        {
            var trivia = source.AsSpan(start, end - start);
            if (trivia.IsEmpty)
            {
                return;
            }

            if (trivia.IndexOfAnyExcept(" \t\r\n") >= 0)
            {
                Copy(start, end);
                return;
            }

            var lastBreak = trivia.LastIndexOfAny('\r', '\n');
            if (lastBreak >= 0)
            {
                var breakStart = start + lastBreak;
                var breakEnd = breakStart + 1;
                if (trivia[lastBreak] == '\n' && lastBreak > 0 && trivia[lastBreak - 1] == '\r')
                {
                    breakStart--;
                }

                if (start > 0)
                {
                    Copy(breakStart, breakEnd);
                }

                if (language == SourceLanguage.Python && end < source.Length)
                {
                    Copy(breakEnd, end);
                }
            }
            else if (start == 0 && language == SourceLanguage.Python)
            {
                Copy(start, end);
            }
            else if (start > 0 && end < source.Length)
            {
                // Keep a separator so adjacent tokens cannot turn into a different token.
                RecordShift(start);
                text.Append(' ');
            }
        }

        void Copy(int start, int end)
        {
            if (end > start)
            {
                RecordShift(start);
                text.Append(source.AsSpan(start, end - start));
            }
        }

        void RecordShift(int start)
        {
            var removed = start - text.Length;
            if (removed != (shifts.Count == 0 ? 0 : shifts[^1].Removed))
            {
                shifts.Add((text.Length, removed));
            }
        }
    }
}
