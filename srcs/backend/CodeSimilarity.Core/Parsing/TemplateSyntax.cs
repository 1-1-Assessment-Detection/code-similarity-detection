using System.Globalization;
using TreeSitter;

namespace CodeSimilarity.Core.Parsing;

internal static class TemplateSyntax
{
    public static List<Unit> Read(SourceText source, Node root)
    {
        var units = new List<Unit>();
        var pending = new Stack<(Node[] Children, List<Unit> Units)>();
        pending.Push((root.Children.ToArray(), units));
        while (pending.TryPop(out var scope))
        {
            var children = scope.Children;
            for (var index = 0; index < children.Length; index++)
            {
                var node = children[index];
                if (!node.IsNamed || node.Type == "comment")
                {
                    continue;
                }

                if (node.Type is "preproc_if" or "preproc_ifdef" or "preproc_elif" or "preproc_elifdef" or "preproc_else")
                {
                    var (branch, members) = ReadPreprocessorBranch(source, node);
                    scope.Units.Add(branch);
                    pending.Push((members, branch.Body!));
                    continue;
                }

                var body = GetDeclarationBody(node);
                var tokens = ReadTokens(source, node, body);
                if (body is null)
                {
                    if (node.Type == "access_specifier" && index + 1 < children.Length && children[index + 1].Type == ":")
                    {
                        tokens.Add(ReadToken(source, children[++index], 0));
                    }

                    if (tokens.Count > 0)
                    {
                        scope.Units.Add(new Unit(tokens.ToArray()));
                    }

                    continue;
                }

                var header = tokens.TakeWhile(token => token.Start < body.StartIndex).ToList();
                var closing = new List<Token>();
                foreach (var child in body.Children)
                {
                    if (child.Type == "{")
                    {
                        header.Add(ReadToken(source, child, 0));
                    }
                    else if (child.Type == "}")
                    {
                        closing.Add(ReadToken(source, child, 0));
                    }
                }

                closing.AddRange(tokens.Where(token => token.Start >= body.EndIndex));
                if (node.Type is "class_specifier" or "struct_specifier" or "union_specifier" or "enum_specifier" &&
                    index + 1 < children.Length && children[index + 1].Type == ";")
                {
                    closing.Add(ReadToken(source, children[++index], 0));
                }

                var unit = new Unit(header.ToArray(), hasBody: true) { Closing = closing.ToArray() };
                scope.Units.Add(unit);
                pending.Push((body.Children.ToArray(), unit.Body!));
            }
        }

        return units;
    }

    public static List<(int Start, int End)> FindMatchingSpans(List<Unit> source, List<Unit> template)
    {
        var spans = new List<(int Start, int End)>();
        var pending = new Stack<(List<Unit> Source, List<Unit> Template)>();
        pending.Push((source, template));

        while (pending.TryPop(out var scopes))
        {
            var sourceUnits = IndexUnits(scopes.Source);
            foreach (var templateGroup in IndexUnits(scopes.Template))
            {
                var sourceGroup = sourceUnits[templateGroup.Key];
                var count = templateGroup.Count();
                if (sourceGroup.Count() != count)
                {
                    continue;
                }

                if (count > 1)
                {
                    // Equal counts identify all repeated leaf occurrences without choosing among extra copies.
                    if (templateGroup.All(unit => unit.Body is null) && sourceGroup.All(unit => unit.Body is null))
                    {
                        AddSpans(sourceGroup.SelectMany(unit => unit.Tokens));
                    }

                    continue;
                }

                var sourceUnit = sourceGroup.Single();
                var templateUnit = templateGroup.Single();
                if ((sourceUnit.Body is null) != (templateUnit.Body is null))
                {
                    continue;
                }

                AddSpans(sourceUnit.Tokens);
                if (sourceUnit.Body is not null && templateUnit.Body is not null)
                {
                    pending.Push((sourceUnit.Body, templateUnit.Body));
                    if (sourceUnit.Closing.Select(token => token.Text).SequenceEqual(templateUnit.Closing.Select(token => token.Text)))
                    {
                        AddSpans(sourceUnit.Closing);
                    }
                }
            }
        }

        return spans;

        void AddSpans(IEnumerable<Token> tokens) => spans.AddRange(tokens.Select(token => (token.Start, token.End)));
    }

    private static ILookup<string, Unit> IndexUnits(IEnumerable<Unit> units) =>
        units.Where(unit => unit.Key is not null).ToLookup(unit => unit.Key!, StringComparer.Ordinal);

    private static (Unit Unit, Node[] Members) ReadPreprocessorBranch(SourceText source, Node node)
    {
        var children = node.Children.ToArray();
        var condition = node.GetChildForField("condition") ?? node.GetChildForField("name");
        var headerEnd = condition?.EndIndex ?? children[0].EndIndex;
        var memberStart = 0;
        while (memberStart < children.Length &&
            (children[memberStart].EndIndex <= headerEnd || children[memberStart].Type is "\n" or "\\n"))
        {
            memberStart++;
        }

        // Keep each branch in its own scope so a changed condition cannot mask unrelated code.
        var header = children[..memberStart].SelectMany(child => ReadTokens(source, child, null)).ToArray();
        var members = children[memberStart..].Where(child => child.Type != "#endif").ToArray();
        var closing = children.Where(child => child.Type == "#endif").SelectMany(child => ReadTokens(source, child, null)).ToArray();
        return (new Unit(header, hasBody: true) { Closing = closing }, members);
    }

    private static Node? GetDeclarationBody(Node node)
    {
        // Unwrap declarations while retaining the wrapper's tokens in the signature.
        var inner = node.Type switch
        {
            "decorated_definition" => node.GetChildForField("definition"),
            "template_declaration" => node.Children.LastOrDefault(child => child.IsNamed && child.Type != "comment"),
            "declaration" or "field_declaration" => node.GetChildForField("type"),
            _ => null
        };
        // Control-flow nodes are compared as whole statements, not as declaration headers.
        var declaration = inner ?? node;
        if (declaration.Type is not ("function_definition" or "class_definition" or "namespace_definition" or
            "linkage_specification" or "class_specifier" or "struct_specifier" or "union_specifier" or "enum_specifier"))
        {
            return null;
        }

        var body = declaration.GetChildForField("body");
        return body?.Type is "block" or "compound_statement" or "declaration_list" or "field_declaration_list" or "enumerator_list"
            ? body
            : null;
    }

    private static List<Token> ReadTokens(SourceText source, Node root, Node? excludedBody)
    {
        var tokens = new List<Token>();
        var pending = new Stack<(Node Node, int Depth)>();
        pending.Push((root, 0));
        while (pending.TryPop(out var current))
        {
            var node = current.Node;
            if (node.Equals(excludedBody) || node.IsMissing || node.Type is "comment" or "line_continuation")
            {
                continue;
            }

            if (node.Type is "string" or "string_literal" or "raw_string_literal" or "char_literal" || !node.Children.Any())
            {
                if (node.StartIndex < node.EndIndex)
                {
                    tokens.Add(ReadToken(source, node, current.Depth));
                }

                continue;
            }

            foreach (var child in node.Children.Reverse())
            {
                pending.Push((child, current.Depth + 1));
            }
        }

        return tokens;
    }

    private static Token ReadToken(SourceText source, Node node, int depth)
    {
        var spelling = source.ParserText[node.StartIndex..node.EndIndex].Replace("\r\n", "\n", StringComparison.Ordinal);
        var key = depth.ToString(CultureInfo.InvariantCulture) + "\0" + node.Type + "\0" + spelling;
        return new Token(key, node.StartIndex, node.EndIndex);
    }

    internal readonly record struct Token(string Text, int Start, int End);

    internal sealed class Unit(Token[] tokens, bool hasBody = false)
    {
        public Token[] Tokens { get; } = tokens;
        public string? Key { get; } = tokens.Length == 0 ? null : string.Join("\0", tokens.Select(token => token.Text));
        public List<Unit>? Body { get; } = hasBody ? [] : null;
        public Token[] Closing { get; init; } = [];
    }
}
