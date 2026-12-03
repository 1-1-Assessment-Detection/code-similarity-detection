using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

[assembly: InternalsVisibleTo("TemplateFilterChecks")]

namespace CodeSimilarity.Core.Preprocessing;

public enum SourceLanguage
{
    Python,
    Cpp
}

/// <summary>A range in the original source, with 1-based lines and UTF-16 columns and an exclusive end.</summary>
public readonly record struct IgnoredRegion(int StartLine, int StartColumn, int EndLine, int EndColumn);

public sealed record TemplateFilterResult(
    string FilteredCode,
    IReadOnlyList<IgnoredRegion> IgnoredRegions,
    int OriginalLineCount,
    int FilteredLineCount);

public static class TemplateFilter
{
    /// <summary>Masks matching template regions for comparison while preserving source coordinates.</summary>
    public static TemplateFilterResult Filter(string sourceCode, string templateCode, SourceLanguage language)
    {
        ArgumentNullException.ThrowIfNull(sourceCode);
        ArgumentNullException.ThrowIfNull(templateCode);
        if (language is not (SourceLanguage.Python or SourceLanguage.Cpp))
        {
            throw new ArgumentOutOfRangeException(nameof(language));
        }

        var lineStarts = GetLineStarts(sourceCode);
        var lineCount = lineStarts.Length - (lineStarts[^1] == sourceCode.Length ? 1 : 0);
        var unchanged = new TemplateFilterResult(sourceCode, [], lineCount, lineCount);
        if (sourceCode.Length == 0 || string.IsNullOrWhiteSpace(templateCode))
        {
            return unchanged;
        }

        var template = CodeStructure.Read(templateCode, language);
        var source = CodeStructure.Read(sourceCode, language);
        if (template is null || source is null)
        {
            return unchanged;
        }

        var tokens = FindMatches(source, template);
        return tokens.Count == 0 ? unchanged : Mask(sourceCode, tokens, lineStarts, lineCount);
    }

    private static List<CodeToken> FindMatches(List<CodeUnit> source, List<CodeUnit> template)
    {
        var matched = new List<CodeToken>();
        var remaining = new Stack<(List<CodeUnit> Source, List<CodeUnit> Template)>();
        remaining.Push((source, template));

        while (remaining.TryPop(out var scopes))
        {
            var sourceUnits = IndexUniqueUnits(scopes.Source);
            var templateUnits = IndexUniqueUnits(scopes.Template);
            foreach (var (key, templateUnit) in templateUnits)
            {
                if (templateUnit is null || !sourceUnits.TryGetValue(key, out var sourceUnit) || sourceUnit is null ||
                    (sourceUnit.Body is null) != (templateUnit.Body is null))
                {
                    continue;
                }

                matched.AddRange(sourceUnit.Tokens);
                if (sourceUnit.Body is not null && templateUnit.Body is not null)
                {
                    remaining.Push((sourceUnit.Body, templateUnit.Body));
                    if (sourceUnit.Closing.Select(token => token.Text).SequenceEqual(templateUnit.Closing.Select(token => token.Text)))
                    {
                        matched.AddRange(sourceUnit.Closing);
                    }
                }
            }
        }

        return matched;
    }

    private static Dictionary<string, CodeUnit?> IndexUniqueUnits(IEnumerable<CodeUnit> units)
    {
        var indexed = new Dictionary<string, CodeUnit?>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            if (unit.Key is string key && !indexed.TryAdd(key, unit))
            {
                // Repetition in either input makes the assignment within this scope ambiguous.
                indexed[key] = null;
            }
        }

        return indexed;
    }

    private static TemplateFilterResult Mask(string source, List<CodeToken> tokens, int[] lineStarts, int lineCount)
    {
        tokens.Sort((first, second) => first.Start.CompareTo(second.Start));
        var filtered = source.ToCharArray();
        var regions = new List<IgnoredRegion>();
        var start = tokens[0].Start;
        var end = tokens[0].End;
        for (var index = 1; index < tokens.Count; index++)
        {
            var token = tokens[index];
            // Group tokens on the same line without swallowing intervening comments.
            if (source.AsSpan(end, token.Start - end).IndexOfAnyExcept(' ', '\t') >= 0)
            {
                AddRegion(start, end);
                start = token.Start;
            }

            end = token.End;
        }

        AddRegion(start, end);
        return new TemplateFilterResult(new string(filtered), regions.AsReadOnly(), lineCount, lineCount);

        void AddRegion(int first, int last)
        {
            for (var offset = first; offset < last; offset++)
            {
                if (filtered[offset] is not ('\r' or '\n'))
                {
                    filtered[offset] = ' ';
                }
            }

            var (startLine, startColumn) = GetPosition(lineStarts, first);
            var (endLine, endColumn) = GetPosition(lineStarts, last);
            regions.Add(new IgnoredRegion(startLine, startColumn, endLine, endColumn));
        }
    }

    private static int[] GetLineStarts(string source)
    {
        var starts = new List<int> { 0 };
        for (var index = 0; index < source.Length; index++)
        {
            if (source[index] is '\r' or '\n')
            {
                if (source[index] == '\r' && index + 1 < source.Length && source[index + 1] == '\n')
                {
                    index++;
                }

                starts.Add(index + 1);
            }
        }

        return starts.ToArray();
    }

    private static (int Line, int Column) GetPosition(int[] lineStarts, int offset)
    {
        var line = Array.BinarySearch(lineStarts, offset);
        if (line < 0)
        {
            line = ~line - 1;
        }

        return (line + 1, offset - lineStarts[line] + 1);
    }
}

internal readonly record struct CodeToken(string Text, int Start, int End);

internal sealed class CodeUnit(CodeToken[] tokens, bool hasBody = false, bool comparable = true)
{
    public CodeToken[] Tokens { get; } = tokens;
    public string? Key { get; } = comparable ? string.Join("\0", tokens.Select(token => token.Text)) : null;
    public List<CodeUnit>? Body { get; } = hasBody ? [] : null;
    public CodeToken[] Closing { get; set; } = [];
}

internal static class CodeStructure
{
    private const string LineBreak = """(?<newline>\r\n|[\r\n])""";
    private const string Word = """[\p{L}_][\p{L}\p{M}\p{Nd}_]*""";
    private const string Operators = """(?:\.\.\.|<<=|>>=|\*\*=|//=|->\*|<=>|<<|>>|==|!=|<=|>=|\+\+|--|&&|\|\||\*\*|//|:=|::|->|\.\*|[+\-*/%@&|^]=|[()[\]{},.:;~!+\-*/%@&|^=<>?])""";
    private const string PythonLiteral = """"(?:[rRuUbB]|[rR][bB]|[bB][rR])?(?:"""(?:\\[\s\S]|(?!""")[^\\])*"""|'''(?:\\[\s\S]|(?!''')[^\\])*'''|(?!"{3})"(?:\\[\s\S]|[^"\\\r\n])*"|(?!'{3})'(?:\\[\s\S]|[^'\\\r\n])*')"""";
    private const string CppLiteral = """(?:u8|[uUL])?(?:R"(?<delimiter>[^ ()\\\t\v\f\r\n]{0,16})\([\s\S]*?\)\k<delimiter>"|"(?:\\[^\r\n]|[^"\\\r\n])*"|'(?:\\[^\r\n]|[^'\\\r\n])*')""";

    // Tokenizing operators and literals before comparing keeps formatting changes from merging tokens.
    private static readonly Regex PythonLexer = new(
        """\G(?:""" + LineBreak + """|(?<skip>[ \t]+|\#[^\r\n]*)|(?<unsupported>(?:[fFtT][rR]?|[rR][fFtT])(?=["']))|""" +
        PythonLiteral + """|(?:[0-9]|\.(?=[0-9]))[\w.]*(?:(?<=[eE])[+-][0-9][\w.]*)?|""" + Word + "|" + Operators + ")");

    private static readonly Regex CppLexer = new(
        """\G(?:""" + LineBreak + """|(?<skip>[ \t\v\f]+|//[^\r\n]*|/\*[\s\S]*?\*/)|""" +
        """\#[ \t]*include[ \t]*(?<include><[^>\r\n]+>|"[^"\r\n]+")(?=[ \t]*(?://|/\*|[\r\n]|\z))|""" +
        CppLiteral + """|(?<unsupported>/\*|(?:u8|[uUL])?R(?=")|<%|%>|<:|:>|%:)|""" +
        """(?:[0-9]|\.(?=[0-9]))[\w.']*(?:(?<=[eEpP])[+-][0-9][\w.']*)?|""" + Word + "|" + Operators + ")");

    public static List<CodeUnit>? Read(string text, SourceLanguage language)
    {
        var tokens = Tokenize(text, language);
        if (tokens is null)
        {
            return null;
        }

        return language == SourceLanguage.Python ? ReadPython(text, tokens) : ReadCpp(tokens.ToArray());
    }

    internal static List<CodeToken>? Tokenize(string text, SourceLanguage language)
    {
        if (text.Contains('\0') || language == SourceLanguage.Cpp && (text.Contains("\\\r") || text.Contains("\\\n")))
        {
            return null;
        }

        var lexer = language == SourceLanguage.Python ? PythonLexer : CppLexer;
        var tokens = new List<CodeToken>();
        var lineHasToken = false;
        for (var offset = 0; offset < text.Length;)
        {
            var match = lexer.Match(text, offset);
            if (!match.Success || match.Groups["unsupported"].Success)
            {
                return null;
            }

            var end = offset + match.Length;
            if (match.Groups["newline"].Success)
            {
                lineHasToken = false;
                if (language == SourceLanguage.Python)
                {
                    tokens.Add(new CodeToken("\n", offset, end));
                }
            }
            else if (!match.Groups["skip"].Success)
            {
                var include = match.Groups["include"];
                if (include.Success && lineHasToken)
                {
                    return null;
                }

                tokens.Add(new CodeToken(include.Success ? "#include " + include.Value : match.Value, offset, end));
                lineHasToken = true;
            }
            else if (match.Value.AsSpan().IndexOfAny('\r', '\n') >= 0)
            {
                lineHasToken = false;
            }

            offset = end;
        }

        return tokens;
    }

    private static List<CodeUnit>? ReadPython(string source, List<CodeToken> tokens)
    {
        var root = new List<CodeUnit>();
        var scopes = new Stack<(int Indent, List<CodeUnit> Units)>();
        scopes.Push((0, root));
        var delimiters = new Stack<string>();
        var statement = new List<CodeToken>();
        var colon = -1;

        foreach (var token in tokens)
        {
            if (token.Text == "\n")
            {
                if (delimiters.Count == 0 && statement.Count > 0)
                {
                    if (!AddStatement())
                    {
                        return null;
                    }

                    statement.Clear();
                    colon = -1;
                }

                continue;
            }

            if (delimiters.Count == 0 && colon < 0 && token.Text == ":")
            {
                colon = statement.Count;
            }

            if (!ReadDelimiter(token.Text, delimiters))
            {
                return null;
            }

            statement.Add(token);
        }

        return delimiters.Count == 0 && (statement.Count == 0 || AddStatement()) ? root : null;

        bool AddStatement()
        {
            var indent = GetPythonIndent(source, statement[0].Start);
            while (scopes.Count > 1 && indent < scopes.Peek().Indent)
            {
                scopes.Pop();
            }

            var scope = scopes.Peek();
            if (indent > scope.Indent)
            {
                var body = scope.Units.LastOrDefault()?.Body;
                if (body is null || body.Count != 0)
                {
                    return false;
                }

                scope = (indent, body);
                scopes.Push(scope);
            }

            var first = statement[0].Text;
            var declaration = first is "class" or "def" || first == "async" && statement.Count > 1 && statement[1].Text == "def";
            var suite = colon >= 0 && (declaration ||
                first is "if" or "elif" or "else" or "for" or "while" or "try" or "except" or "finally" or "with" or "async" or "match" or "case");
            if (!suite)
            {
                scope.Units.Add(new CodeUnit(statement.ToArray(), comparable: first != "@"));
                return true;
            }

            // Treat control-flow suites as opaque. An identical 'else:' can belong to a different condition.
            var unit = new CodeUnit(statement.GetRange(0, colon + 1).ToArray(), hasBody: true, comparable: declaration);
            if (colon + 1 < statement.Count)
            {
                unit.Body!.Add(new CodeUnit(statement.GetRange(colon + 1, statement.Count - colon - 1).ToArray()));
            }

            scope.Units.Add(unit);
            return true;
        }
    }

    private static int GetPythonIndent(string source, int offset)
    {
        var start = offset;
        while (start > 0 && source[start - 1] is not ('\r' or '\n'))
        {
            start--;
        }

        var indent = 0;
        for (var index = start; index < offset; index++)
        {
            indent = source[index] == '\t' ? (indent / 8 + 1) * 8 : indent + 1;
        }

        return indent;
    }

    private static List<CodeUnit>? ReadCpp(CodeToken[] tokens)
    {
        var root = new List<CodeUnit>();
        var scopes = new Stack<(List<CodeUnit> Units, CodeUnit? Owner, bool TypeDefinition)>();
        scopes.Push((root, null, false));
        var delimiters = new Stack<string>();
        var start = 0;

        for (var index = 0; index < tokens.Length; index++)
        {
            var text = tokens[index].Text;
            if (delimiters.Count > 0)
            {
                if (!ReadDelimiter(text, delimiters))
                {
                    return null;
                }

                continue;
            }

            var scope = scopes.Peek();
            if (text.StartsWith("#include ", StringComparison.Ordinal))
            {
                if (start != index)
                {
                    return null;
                }

                scope.Units.Add(new CodeUnit([tokens[index]]));
                start = index + 1;
            }
            else if (text == "{")
            {
                var header = tokens[start..index];
                var kind = ClassifyCppBlock(header);
                if (kind == CppBlock.Expression)
                {
                    // Braced initializers and lambdas stay part of their enclosing statement.
                    delimiters.Push(text);
                    continue;
                }

                var unit = new CodeUnit(tokens[start..(index + 1)], hasBody: true, comparable: kind != CppBlock.Control);
                scope.Units.Add(unit);
                scopes.Push((unit.Body!, unit, kind == CppBlock.Type));
                start = index + 1;
            }
            else if (text == "}")
            {
                if (scope.Owner is null)
                {
                    return null;
                }

                var closingStart = index;
                if (scope.TypeDefinition && index + 1 < tokens.Length && tokens[index + 1].Text == ";")
                {
                    index++;
                }

                scope.Owner.Closing = tokens[closingStart..(index + 1)];
                scopes.Pop();
                start = index + 1;
            }
            else if (text == ";" || (scope.TypeDefinition && text == ":" && index == start + 1 &&
                tokens[start].Text is "public" or "protected" or "private"))
            {
                if (index > start)
                {
                    scope.Units.Add(new CodeUnit(tokens[start..(index + 1)], comparable: !IsCppControl(tokens[start].Text)));
                }

                start = index + 1;
            }
            else if (!ReadDelimiter(text, delimiters))
            {
                return null;
            }
        }

        return scopes.Count == 1 && delimiters.Count == 0 && start == tokens.Length ? root : null;
    }

    private static CppBlock ClassifyCppBlock(CodeToken[] header)
    {
        if (header.Length == 0)
        {
            return CppBlock.Control;
        }

        var first = header[0].Text;
        if (IsCppControl(first))
        {
            return CppBlock.Control;
        }

        if (first is "namespace" || first == "extern" && header.Length == 2 && header[1].Text.StartsWith('"'))
        {
            return CppBlock.Declaration;
        }

        var typeName = first == "enum" && header.Length > 1 && header[1].Text is "class" or "struct" ? 2 : 1;
        if (first is "class" or "struct" or "union" or "enum" &&
            header.Length > typeName && IsIdentifier(header[typeName].Text) &&
            (header.Length == typeName + 1 || header[typeName + 1].Text is ":" or "final"))
        {
            return CppBlock.Type;
        }

        var open = Array.FindIndex(header, token => token.Text == "(");
        var close = Array.FindLastIndex(header, token => token.Text == ")");
        if (open >= 2 && close > open && IsIdentifier(header[open - 1].Text) &&
            first is not ("return" or "co_return" or "throw" or "new" or "requires") &&
            !header[..open].Any(token => token.Text is "=" or "[" or "." or "->") &&
            header[(close + 1)..].All(token => token.Text is "const" or "volatile" or "noexcept" or "override" or "final" or "&" or "&&"))
        {
            return CppBlock.Declaration;
        }

        return CppBlock.Expression;
    }

    private static bool IsIdentifier(string token) => char.IsLetter(token[0]) || token[0] == '_';

    private static bool IsCppControl(string token) =>
        token is "if" or "else" or "for" or "while" or "switch" or "do" or "try" or "catch" or "case" or "default";

    private static bool ReadDelimiter(string text, Stack<string> delimiters)
    {
        switch (text)
        {
            case "(":
            case "[":
            case "{":
                delimiters.Push(text);
                return true;
            case ")":
                return delimiters.TryPop(out var parenthesis) && parenthesis == "(";
            case "]":
                return delimiters.TryPop(out var bracket) && bracket == "[";
            case "}":
                return delimiters.TryPop(out var brace) && brace == "{";
            default:
                return true;
        }
    }

    private enum CppBlock
    {
        Expression,
        Declaration,
        Type,
        Control
    }
}
