using CodeSimilarity.Core.Preprocessing;

namespace CodeSimilarity.Core.Parsing;

internal sealed class SourceText
{
    private readonly int[] lineStarts;

    public SourceText(string source)
    {
        var starts = new List<int> { 0 };
        char[]? parserText = null;
        for (var index = 0; index < source.Length; index++)
        {
            if (source[index] == '\r')
            {
                if (index + 1 < source.Length && source[index + 1] == '\n')
                {
                    index++;
                }
                else
                {
                    // Tree-sitter recognizes LF. A one-character substitution preserves offsets.
                    parserText ??= source.ToCharArray();
                    parserText[index] = '\n';
                }
            }
            else if (source[index] != '\n')
            {
                continue;
            }

            starts.Add(index + 1);
        }

        lineStarts = starts.ToArray();
        ParserText = parserText is null ? source : new string(parserText);
    }

    public string ParserText { get; }

    public (int Start, int End) ToOffsets(IgnoredRegion region) => (
        lineStarts[region.StartLine - 1] + region.StartColumn - 1,
        lineStarts[region.EndLine - 1] + region.EndColumn - 1);

    public (int Line, int Column) ToPosition(int offset)
    {
        var line = Array.BinarySearch(lineStarts, offset);
        if (line < 0)
        {
            line = ~line - 1;
        }

        return (line + 1, offset - lineStarts[line] + 1);
    }
}
