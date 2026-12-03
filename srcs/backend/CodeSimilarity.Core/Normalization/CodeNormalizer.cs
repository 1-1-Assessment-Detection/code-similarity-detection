using System.Globalization;
using CodeSimilarity.Core.Parsing;
using TreeSitter;

namespace CodeSimilarity.Core.Normalization;

internal readonly record struct NormalizedToken(string Value, int StartOffset, int EndOffset);

internal readonly record struct TokenSegment(int Start, int End);

internal sealed record NormalizedCode(NormalizedToken[] Tokens, TokenSegment[] Segments);

internal static class CodeNormalizer
{
    public static NormalizedCode Normalize(Node root, SourceText source, (int Start, int End)[] ignored)
    {
        var tokens = new List<NormalizedToken>();
        var segments = new List<TokenSegment>();
        var segmentStart = 0;
        var regionIndex = 0;
        var previousBlockDepth = 0;
        var current = root;
        var blockDepth = 0;
        using var cursor = root.Walk();

        while (true)
        {
            var type = current.Type;
            var isLiteral = type is "string" or "string_literal" or "raw_string_literal" or "char_literal";
            if (!isLiteral && type != "comment" && cursor.GotoFirstChild())
            {
                if (type == "block")
                {
                    blockDepth++;
                }

                current = cursor.CurrentNode;
                continue;
            }

            AddToken(current, type, blockDepth);

            while (!cursor.GotoNextSibling())
            {
                if (!cursor.GotoParent())
                {
                    CloseSegment();
                    return new NormalizedCode(tokens.ToArray(), segments.ToArray());
                }

                if (cursor.CurrentNode.Type == "block")
                {
                    blockDepth--;
                }
            }

            current = cursor.CurrentNode;
        }

        void AddToken(Node node, string type, int depth)
        {
            if (type is "comment" or "line_continuation" or "ERROR" or "module" or "translation_unit" || node.IsMissing)
            {
                return;
            }

            var start = node.StartIndex;
            var end = node.EndIndex;
            if (end <= start)
            {
                return;
            }

            while (regionIndex < ignored.Length && ignored[regionIndex].End <= start)
            {
                CloseSegment();
                regionIndex++;
            }

            if (regionIndex < ignored.Length && ignored[regionIndex].Start < end)
            {
                // A fingerprint or match must never span a region masked by Issue #21.
                CloseSegment();
                return;
            }

            var spelling = type switch
            {
                "identifier" or "field_identifier" or "type_identifier" or "namespace_identifier" => type,
                _ => source.ParserText[start..end].Replace("\r\n", "\n", StringComparison.Ordinal)
            };
            var value = type + "\0" + spelling;
            if (tokens.Count > segmentStart && depth != previousBlockDepth)
            {
                value = (depth - previousBlockDepth).ToString(CultureInfo.InvariantCulture) + "\0" + value;
            }

            tokens.Add(new NormalizedToken(value, start, end));
            previousBlockDepth = depth;
        }

        void CloseSegment()
        {
            if (segmentStart < tokens.Count)
            {
                segments.Add(new TokenSegment(segmentStart, tokens.Count));
                segmentStart = tokens.Count;
            }
        }
    }
}
