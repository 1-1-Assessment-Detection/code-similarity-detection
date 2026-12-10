using CodeSimilarity.AiHarness.Models;
using CodeSimilarity.Core.Preprocessing;

namespace CodeSimilarity.AiHarness.Normalization;

/// <summary>Tokenizes Python and C++ snippets while stripping comments and formatting.</summary>
public static class SnippetNormalizer
{
    public const string IdentifierPlaceholder = "$ID";

    private static readonly HashSet<string> CppKeywords = new(StringComparer.Ordinal)
    {
        "auto", "bool", "break", "case", "catch", "char", "class", "const", "constexpr",
        "const_cast", "continue", "default", "delete", "do", "double", "dynamic_cast",
        "else", "enum", "explicit", "extern", "false", "float", "for", "friend", "goto",
        "if", "inline", "int", "long", "namespace", "new", "nullptr", "operator",
        "private", "protected", "public", "reinterpret_cast", "return", "short", "signed",
        "sizeof", "static", "static_cast", "struct", "switch", "template", "this", "throw",
        "true", "try", "typedef", "typename", "unsigned", "using", "virtual", "void",
        "while", "include", "define", "ifdef", "ifndef", "endif", "pragma", "override", "final"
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
            throw new ArgumentOutOfRangeException(nameof(language));
        if (!Enum.IsDefined(matchMode))
            throw new ArgumentOutOfRangeException(nameof(matchMode));
        if (string.IsNullOrWhiteSpace(source))
            return [];

        var text = source.TrimStart('\uFEFF')
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
        return ScanTokens(text, language == SourceLanguage.Python, matchMode);
    }

    private static IReadOnlyList<string> ScanTokens(string text, bool isPython, FrequencyMatchMode matchMode)
    {
        var keywords = isPython ? PythonKeywords : CppKeywords;
        var operators = isPython ? PythonMultiCharOperators : CppMultiCharOperators;
        var tokens = new List<string>();
        var i = 0;

        while (i < text.Length)
        {
            var ch = text[i];
            if (char.IsWhiteSpace(ch))
            {
                i++;
                continue;
            }

            if (ch == '\\' && i + 1 < text.Length && text[i + 1] == '\n')
            {
                i += 2;
                continue;
            }

            if (TrySkipComment(text, i, isPython, out var next))
            {
                i = next;
                continue;
            }

            if (TryReadString(text, i, isPython, out next))
            {
                tokens.Add(text[i..next]);
                i = next;
                continue;
            }

            if (char.IsAsciiDigit(ch) || (ch == '.' && i + 1 < text.Length && char.IsAsciiDigit(text[i + 1])))
            {
                next = ReadNumber(text, i);
                tokens.Add(text[i..next]);
                i = next;
                continue;
            }

            if (char.IsLetter(ch) || ch == '_')
            {
                var start = i++;
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_')) i++;
                var word = text[start..i];
                tokens.Add(matchMode == FrequencyMatchMode.NormalizedIdentifier && !keywords.Contains(word)
                    ? IdentifierPlaceholder
                    : word);
                continue;
            }

            if (TryMatchOperator(text, i, operators, out var op))
            {
                tokens.Add(op);
                i += op.Length;
                continue;
            }

            tokens.Add(text[i..(i + 1)]);
            i++;
        }

        return tokens;
    }

    private static bool TrySkipComment(string text, int start, bool isPython, out int next)
    {
        var span = text.AsSpan(start);
        if (isPython)
        {
            if (span[0] != '#')
            {
                next = start;
                return false;
            }

            var nl = span.IndexOf('\n');
            next = nl < 0 ? text.Length : start + nl;
            return true;
        }

        if (span.StartsWith("//", StringComparison.Ordinal))
        {
            var nl = span.IndexOf('\n');
            next = nl < 0 ? text.Length : start + nl;
            return true;
        }

        if (span.StartsWith("/*", StringComparison.Ordinal))
        {
            var close = span[2..].IndexOf("*/", StringComparison.Ordinal);
            next = close < 0 ? text.Length : start + close + 4;
            return true;
        }

        next = start;
        return false;
    }

    private static bool TryReadString(string text, int start, bool isPython, out int next) =>
        isPython ? TryReadPythonString(text, start, out next) : TryReadCppString(text, start, out next);

    private static bool TryReadCppString(string text, int start, out int next)
    {
        next = start;
        if (text.AsSpan(start).StartsWith("R\"(", StringComparison.Ordinal))
        {
            var close = text.IndexOf(")\"", start + 3, StringComparison.Ordinal);
            next = close < 0 ? text.Length : close + 2;
            return true;
        }

        if (text[start] is not ('"' or '\'')) return false;

        var quote = text[start];
        var i = start + 1;
        while (i < text.Length)
        {
            var ch = text[i++];
            if (ch == '\\' && i < text.Length) i++;
            else if (ch == quote || ch == '\n') break;
        }

        next = i;
        return true;
    }

    private static bool TryReadPythonString(string text, int start, out int next)
    {
        next = start;
        var prefixLen = 0;
        while (prefixLen < 2 && start + prefixLen < text.Length &&
               text[start + prefixLen] is 'r' or 'R' or 'u' or 'U' or 'b' or 'B' or 'f' or 'F')
            prefixLen++;

        var quotePos = start + prefixLen;
        if (quotePos >= text.Length || text[quotePos] is not ('"' or '\'')) return false;

        if (prefixLen == 2)
        {
            var a = char.ToLowerInvariant(text[start]);
            var b = char.ToLowerInvariant(text[start + 1]);
            if (!((a == 'r' && b is 'b' or 'f') || (b == 'r' && a is 'b' or 'f'))) return false;
        }

        var quote = text[quotePos];
        var isTriple = quotePos + 2 < text.Length && text[quotePos + 1] == quote && text[quotePos + 2] == quote;
        var i = isTriple ? quotePos + 3 : quotePos + 1;

        while (i < text.Length)
        {
            if (text[i] == '\\' && i + 1 < text.Length)
            {
                i += 2;
                continue;
            }

            if (isTriple)
            {
                if (text[i] == quote && i + 2 < text.Length && text[i + 1] == quote && text[i + 2] == quote)
                {
                    i += 3;
                    break;
                }
            }
            else if (text[i] == quote || text[i] == '\n')
            {
                i++;
                break;
            }

            i++;
        }

        next = i;
        return true;
    }

    private static int ReadNumber(string text, int start)
    {
        var i = start;
        var isHex = text.AsSpan(start).StartsWith("0x", StringComparison.OrdinalIgnoreCase);

        while (i < text.Length)
        {
            var ch = text[i];
            if (!char.IsLetterOrDigit(ch) && ch is not ('_' or '.')) break;

            if (!isHex && ch is 'e' or 'E' && i + 2 < text.Length &&
                text[i + 1] is '+' or '-' && char.IsAsciiDigit(text[i + 2]))
            {
                i += 2;
                continue;
            }

            i++;
        }

        return i;
    }

    private static bool TryMatchOperator(string text, int start, string[] operators, out string matched)
    {
        var span = text.AsSpan(start);
        foreach (var op in operators)
        {
            if (span.StartsWith(op, StringComparison.Ordinal))
            {
                matched = op;
                return true;
            }
        }

        matched = string.Empty;
        return false;
    }
}
