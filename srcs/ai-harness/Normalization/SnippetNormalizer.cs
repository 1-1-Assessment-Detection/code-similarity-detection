using System.Text;
using CodeSimilarity.AiHarness.Models;
using CodeSimilarity.Core.Preprocessing;

namespace CodeSimilarity.AiHarness.Normalization;

/// <summary>
/// Tokenizes Python and C++ code while stripping comments and formatting differences.
/// Designed to work on partial code snippets that cannot be parsed as a full syntax tree.
/// </summary>
public static class SnippetNormalizer
{
    public const string IdentifierPlaceholder = "$ID";

    private static readonly HashSet<string> CppKeywords = new(StringComparer.Ordinal)
    {
        "alignas", "alignof", "and", "and_eq", "asm", "auto", "bitand", "bitor", "bool", "break",
        "case", "catch", "char", "char8_t", "char16_t", "char32_t", "class", "compl", "concept",
        "const", "consteval", "constexpr", "constinit", "const_cast", "continue", "co_await",
        "co_return", "co_yield", "decltype", "default", "delete", "do", "double", "dynamic_cast",
        "else", "enum", "explicit", "export", "extern", "false", "float", "for", "friend", "goto",
        "if", "inline", "int", "long", "mutable", "namespace", "new", "noexcept", "not", "not_eq",
        "nullptr", "operator", "or", "or_eq", "private", "protected", "public", "register",
        "reinterpret_cast", "requires", "return", "short", "signed", "sizeof", "static",
        "static_assert", "static_cast", "struct", "switch", "template", "this", "thread_local",
        "throw", "true", "try", "typedef", "typeid", "typename", "union", "unsigned", "using",
        "virtual", "void", "volatile", "wchar_t", "while", "xor", "xor_eq",
        "include", "define", "ifdef", "ifndef", "endif", "pragma", "override", "final"
    };

    private static readonly HashSet<string> PythonKeywords = new(StringComparer.Ordinal)
    {
        "False", "None", "True", "and", "as", "assert", "async", "await", "break", "case",
        "class", "continue", "def", "del", "elif", "else", "except", "finally", "for", "from",
        "global", "if", "import", "in", "is", "lambda", "match", "nonlocal", "not", "or",
        "pass", "raise", "return", "try", "while", "with", "yield"
    };

    private static readonly string[] CppMultiCharOperators =
    [
        "...", "<<=", ">>=", "<=>", "->*",
        "<<", ">>", "==", "!=", "<=", ">=", "++", "--", "&&", "||", "::", "->", ".*",
        "+=", "-=", "*=", "/=", "%=", "&=", "|=", "^="
    ];

    private static readonly string[] PythonMultiCharOperators =
    [
        "...", "**=", "//=", "<<=", ">>=",
        "**", "//", "<<", ">>", "==", "!=", "<=", ">=", ":=", "->",
        "+=", "-=", "*=", "/=", "%=", "@=", "&=", "|=", "^="
    ];

    public static IReadOnlyList<string> Tokenize(
        string? source,
        SourceLanguage language,
        FrequencyMatchMode matchMode = FrequencyMatchMode.NormalizedToken)
    {
        if (language is not (SourceLanguage.Python or SourceLanguage.Cpp))
        {
            throw new ArgumentOutOfRangeException(nameof(language));
        }

        if (!Enum.IsDefined(matchMode))
        {
            throw new ArgumentOutOfRangeException(nameof(matchMode));
        }

        if (string.IsNullOrWhiteSpace(source))
        {
            return [];
        }

        var normalizedText = NormalizeLineEndingsAndBom(source);
        return ScanTokens(normalizedText, language, matchMode);
    }

    private static string NormalizeLineEndingsAndBom(string text)
    {
        if (!text.Contains('\r') && !text.Contains('\uFEFF'))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        for (var index = 0; index < text.Length; index++)
        {
            var current = text[index];
            if (current == '\uFEFF')
            {
                continue;
            }

            if (current == '\r')
            {
                if (index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }

                builder.Append('\n');
            }
            else
            {
                builder.Append(current);
            }
        }

        return builder.ToString();
    }

    private static IReadOnlyList<string> ScanTokens(
        string text,
        SourceLanguage language,
        FrequencyMatchMode matchMode)
    {
        var isPython = language == SourceLanguage.Python;
        var keywords = isPython ? PythonKeywords : CppKeywords;
        var operators = isPython ? PythonMultiCharOperators : CppMultiCharOperators;
        var tokens = new List<string>();
        var index = 0;

        while (index < text.Length)
        {
            var current = text[index];

            if (char.IsWhiteSpace(current))
            {
                index++;
                continue;
            }

            // Explicit line continuation ('\' + newline) joins lines without emitting a token.
            if (current == '\\' && index + 1 < text.Length && text[index + 1] == '\n')
            {
                index += 2;
                continue;
            }

            if (TrySkipComment(text, index, isPython, out var afterComment))
            {
                index = afterComment;
                continue;
            }

            if (TryReadStringLiteral(text, index, isPython, out var afterString))
            {
                tokens.Add(text[index..afterString]);
                index = afterString;
                continue;
            }

            if (IsNumberStart(text, index))
            {
                var afterNumber = ReadNumber(text, index, allowCppDigitSeparator: !isPython);
                tokens.Add(text[index..afterNumber]);
                index = afterNumber;
                continue;
            }

            if (IsIdentifierStart(current))
            {
                var start = index++;
                while (index < text.Length && IsIdentifierPart(text[index]))
                {
                    index++;
                }

                var word = text[start..index];
                tokens.Add(matchMode == FrequencyMatchMode.NormalizedIdentifier && !keywords.Contains(word)
                    ? IdentifierPlaceholder
                    : word);
                continue;
            }

            if (TryMatchOperator(text, index, operators, out var op))
            {
                tokens.Add(op);
                index += op.Length;
                continue;
            }

            tokens.Add(text[index..(index + 1)]);
            index++;
        }

        return tokens;
    }

    private static bool TrySkipComment(string text, int start, bool isPython, out int nextIndex)
    {
        var span = text.AsSpan(start);

        if (isPython)
        {
            if (span[0] != '#')
            {
                nextIndex = start;
                return false;
            }

            var newlineOffset = span.IndexOf('\n');
            nextIndex = newlineOffset < 0 ? text.Length : start + newlineOffset;
            return true;
        }

        if (span.StartsWith("//", StringComparison.Ordinal))
        {
            var cursor = start + 2;
            while (cursor < text.Length)
            {
                // In C++, a trailing backslash splices the next line into the same // comment.
                if (text[cursor] == '\\' && cursor + 1 < text.Length && text[cursor + 1] == '\n')
                {
                    cursor += 2;
                    continue;
                }

                if (text[cursor] == '\n')
                {
                    break;
                }

                cursor++;
            }

            nextIndex = cursor;
            return true;
        }

        if (span.StartsWith("/*", StringComparison.Ordinal))
        {
            var closeOffset = span[2..].IndexOf("*/", StringComparison.Ordinal);
            nextIndex = closeOffset < 0 ? text.Length : start + 2 + closeOffset + 2;
            return true;
        }

        nextIndex = start;
        return false;
    }

    private static bool TryReadStringLiteral(string text, int start, bool isPython, out int nextIndex) =>
        isPython
            ? TryReadPythonString(text, start, out nextIndex)
            : TryReadCppRawString(text, start, out nextIndex) || TryReadCppQuotedLiteral(text, start, out nextIndex);

    private static int SkipCppEncodingPrefix(string text, int start)
    {
        var span = text.AsSpan(start);
        if (span.StartsWith("u8", StringComparison.Ordinal))
        {
            return start + 2;
        }

        return span.Length > 0 && span[0] is 'u' or 'U' or 'L' ? start + 1 : start;
    }

    private static bool TryReadCppRawString(string text, int start, out int nextIndex)
    {
        nextIndex = start;
        var cursor = SkipCppEncodingPrefix(text, start);
        if (!text.AsSpan(cursor).StartsWith("R\"", StringComparison.Ordinal))
        {
            return false;
        }

        cursor += 2;
        var delimiterStart = cursor;
        while (cursor < text.Length && text[cursor] != '(')
        {
            var ch = text[cursor];
            if (char.IsWhiteSpace(ch) || ch is ')' or '\\' || cursor - delimiterStart > 16)
            {
                return false;
            }

            cursor++;
        }

        if (cursor >= text.Length || text[cursor] != '(')
        {
            return false;
        }

        var closing = ")" + text[delimiterStart..cursor] + "\"";
        var closeIndex = text.IndexOf(closing, cursor + 1, StringComparison.Ordinal);
        nextIndex = closeIndex < 0 ? text.Length : closeIndex + closing.Length;
        return true;
    }

    private static bool TryReadCppQuotedLiteral(string text, int start, out int nextIndex)
    {
        nextIndex = start;
        var cursor = SkipCppEncodingPrefix(text, start);
        if (cursor >= text.Length || text[cursor] is not ('"' or '\''))
        {
            return false;
        }

        var quote = text[cursor++];
        while (cursor < text.Length)
        {
            var ch = text[cursor++];
            if (ch == '\\' && cursor < text.Length)
            {
                cursor++;
            }
            else if (ch == quote || ch == '\n')
            {
                break;
            }
        }

        nextIndex = cursor;
        return true;
    }

    private static bool TryReadPythonString(string text, int start, out int nextIndex)
    {
        nextIndex = start;
        var prefixLength = 0;
        while (prefixLength < 2 &&
               start + prefixLength < text.Length &&
               text[start + prefixLength] is 'r' or 'R' or 'u' or 'U' or 'b' or 'B' or 'f' or 'F')
        {
            prefixLength++;
        }

        var quoteStart = start + prefixLength;
        if (quoteStart >= text.Length || text[quoteStart] is not ('"' or '\''))
        {
            return false;
        }

        if (!IsValidPythonStringPrefix(text.AsSpan(start, prefixLength)))
        {
            return false;
        }

        var quote = text[quoteStart];
        var isTriple = quoteStart + 2 < text.Length &&
                       text[quoteStart + 1] == quote &&
                       text[quoteStart + 2] == quote;
        var cursor = isTriple ? quoteStart + 3 : quoteStart + 1;

        while (cursor < text.Length)
        {
            var ch = text[cursor];
            if (ch == '\\' && cursor + 1 < text.Length)
            {
                cursor += 2;
                continue;
            }

            if (isTriple)
            {
                if (ch == quote && cursor + 2 < text.Length && text[cursor + 1] == quote && text[cursor + 2] == quote)
                {
                    // Consume quotes directly before the closing delimiter (e.g. """say "hi"""").
                    while (cursor + 3 < text.Length && text[cursor + 3] == quote)
                    {
                        cursor++;
                    }

                    cursor += 3;
                    break;
                }
            }
            else if (ch == quote || ch == '\n')
            {
                cursor++;
                break;
            }

            cursor++;
        }

        nextIndex = cursor;
        return true;
    }

    private static bool IsValidPythonStringPrefix(ReadOnlySpan<char> prefix)
    {
        if (prefix.Length < 2)
        {
            return true;
        }

        var first = char.ToLowerInvariant(prefix[0]);
        var second = char.ToLowerInvariant(prefix[1]);
        return (first == 'r' && second is 'b' or 'f') || (second == 'r' && first is 'b' or 'f');
    }

    private static bool IsNumberStart(string text, int index) =>
        char.IsAsciiDigit(text[index]) ||
        (text[index] == '.' && index + 1 < text.Length && char.IsAsciiDigit(text[index + 1]));

    private static int ReadNumber(string text, int start, bool allowCppDigitSeparator)
    {
        var cursor = start;
        var isHex = text.AsSpan(start).StartsWith("0x", StringComparison.OrdinalIgnoreCase);

        while (cursor < text.Length)
        {
            var ch = text[cursor];
            if (!char.IsLetterOrDigit(ch) && ch is not ('_' or '.') && !(allowCppDigitSeparator && ch == '\''))
            {
                break;
            }

            // Decimal floats use e/E exponents while hex floats use p/P (so 0x1E+a splits at '+').
            var isExponentMarker = isHex ? ch is 'p' or 'P' : ch is 'e' or 'E';
            if (isExponentMarker &&
                cursor + 2 < text.Length &&
                text[cursor + 1] is '+' or '-' &&
                char.IsAsciiDigit(text[cursor + 2]))
            {
                cursor += 2;
                continue;
            }

            cursor++;
        }

        return cursor;
    }

    private static bool TryMatchOperator(string text, int start, string[] operators, out string matched)
    {
        var remaining = text.AsSpan(start);
        foreach (var op in operators)
        {
            if (remaining.StartsWith(op, StringComparison.Ordinal))
            {
                matched = op;
                return true;
            }
        }

        matched = string.Empty;
        return false;
    }

    private static bool IsIdentifierStart(char ch) => char.IsLetter(ch) || ch == '_';

    private static bool IsIdentifierPart(char ch) => char.IsLetterOrDigit(ch) || ch == '_';
}
