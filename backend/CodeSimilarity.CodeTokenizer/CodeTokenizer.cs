using TreeSitter;

namespace CodeSimilarity.CodeTokenizer;

// Start và Count tính theo token. Text giữ nguyên tên thư viện và alias.
public sealed record TokenizedSource(List<Token> Tokens, List<(int Start, int Count, string Text)> Imports)
{
    public List<SyntaxBoundary> Boundaries { get; } = [];
    // Khoảng token của vùng lỗi. Count = 0 biểu thị vị trí thiếu token, không chèn ký tự giả.
    public List<(int Start, int Count)> ErrorRanges { get; } = [];
    public bool HasSyntaxError { get; internal set; }
}

// Các chỉ số tính cả token cuối. Chỉ giữ con trực tiếp để phân biệt lệnh mẫu với lệnh trong if/for.
public sealed record SyntaxBoundary(string Type, int Start, int End, SyntaxBody? Body = null);
// CloseBrace = null khi Tree-sitter chỉ suy ra dấu đóng mà file không có token đó.
public sealed record SyntaxBody(int OpenBrace, int? CloseBrace, List<SyntaxBoundary> Members);

/// <summary>
/// Tách nội dung 1 file bài nộp thành danh sách token bằng Tree-sitter.
/// Bỏ comment, bỏ khoảng trắng, chuẩn hoá mọi tên (biến/hàm/class...) thành "ID".
/// </summary>
public static class CodeTokenizer
{
    public const string IdentifierType = "ID";

    public static List<Token> Tokenize(string sourceCode, string language)
        => Tokenize(sourceCode, language, null);

    /// <summary>Lấy token, khai báo thư viện và biên C++ trong cùng một lần phân tích mã nguồn.</summary>
    public static TokenizedSource TokenizeWithImports(string sourceCode, string language)
    {
        var source = new TokenizedSource([], []);
        Tokenize(sourceCode, language, source);
        return source;
    }

    private static List<Token> Tokenize(string sourceCode, string language, TokenizedSource? source)
    {
        using var tsLanguage = LoadLanguage(language);
        using var parser = new Parser(tsLanguage);
        using var tree = parser.Parse(sourceCode);

        if (tree?.RootNode is not { } root) return [];
        if (source == null) return NodeTokens(root);
        var tokens = source.Tokens;
        var grammar = ToGrammarName(language);
        if (grammar is not ("Cpp" or "Python"))
        {
            Collect(root, tokens);
            return tokens;
        }

        // HasError lan lên node cha. Một lỗi ở cuối file vẫn có thể để lại nhiều hàm hợp lệ.
        source.HasSyntaxError = grammar == "Cpp" && root.HasError;
        foreach (var child in root.Children)
        {
            var start = tokens.Count;
            if (grammar == "Cpp")
                CollectBoundary(child, source, source.Boundaries);
            else
                Collect(child, tokens);
            if (child.Type is not ("preproc_include" or "import_statement" or "import_from_statement")
                || child.HasError || tokens.Count == start) continue;

            // So khớp cả câu lệnh, bỏ qua khoảng cách giữa các token.
            var text = string.Join(" ", tokens.Skip(start).Select(t => t.Text));
            source.Imports.Add((start, tokens.Count - start, text));
        }
        return tokens;
    }

    /// <summary>
    /// Duyệt cây theo thứ tự mã nguồn, lưu chỉ số của khai báo và các lệnh trong thân.
    /// Mỗi nhánh chỉ thu thập token một lần để tọa độ và thứ tự khớp với Tokenize.
    /// </summary>
    private static void CollectBoundary(Node node, TokenizedSource source, List<SyntaxBoundary> siblings)
    {
        var tokens = source.Tokens;
        var start = tokens.Count;
        // Khi parser mất node hàm, các lệnh còn nguyên có thể nằm trong ERROR hoặc khối ngoặc trần.
        // Không đi xuyên thân if/for vì lệnh bên trong có thể là logic riêng của sinh viên.
        if (source.HasSyntaxError && node.Type is "ERROR" or "compound_statement" &&
            node.Children is { Count: > 0 } parts)
        {
            foreach (var part in parts)
                CollectBoundary(part, source, siblings);
            if (node.Type == "ERROR") source.ErrorRanges.Add((start, tokens.Count - start));
            return;
        }

        SyntaxBody? body = null;
        // Thân namespace là declaration_list. Lưu các hàm trong Members để giữ được phạm vi bao ngoài.
        if (node.Type is "function_definition" or "class_specifier" or "struct_specifier" or "namespace_definition" &&
            node.GetChildForField("body") is { } block &&
            block.Children is [{ Type: "{", IsMissing: false }, .., { Type: "}" }] children)
        {
            foreach (var child in node.Children)
            {
                if (child.Id != block.Id)
                {
                    Collect(child, tokens);
                    continue;
                }

                var open = tokens.Count;
                AddLeaf(children[0], tokens);
                var members = new List<SyntaxBoundary>();
                for (var i = 1; i < children.Count - 1; i++)
                    CollectBoundary(children[i], source, members);
                // AddLeaf bỏ qua node thiếu. Dùng tokens.Count làm chỉ số khi đó sẽ trỏ sang lệnh kế tiếp.
                var missing = children[^1].IsMissing;
                if (missing) source.ErrorRanges.Add((tokens.Count, 0));
                body = new SyntaxBody(open, missing ? null : tokens.Count, members);
                AddLeaf(children[^1], tokens);
            }
        }
        else
        {
            Collect(node, tokens);
            if (node.HasError || node.IsMissing) source.ErrorRanges.Add((start, tokens.Count - start));
        }

        if (tokens.Count == start) return;
        // Tree-sitter đặt dấu ; sau class/struct và dấu : sau public/private ở cùng cấp.
        if (siblings.Count > 0 &&
            (node.Type == ";" && siblings[^1].Type is "class_specifier" or "struct_specifier" ||
             node.Type == ":" && siblings[^1].Type == "access_specifier"))
            siblings[^1] = siblings[^1] with { End = tokens.Count - 1 };
        else
            siblings.Add(new SyntaxBoundary(node.Type, start, tokens.Count - 1, body));
    }

    /// <summary>
    /// Nhận diện khung một hàm độc lập có tối đa một lệnh mẫu. Chỉ trả về các
    /// khoảng thuộc khung, giữ nguyên các lệnh sinh viên chèn vào giữa.
    /// </summary>
    public static List<(Token First, Token Last)> FindShortFunctionRegions(
        string template, string submission, string language)
    {
        if (ToGrammarName(language) is not ("Cpp" or "Python")) return [];

        using var grammar = LoadLanguage(language);
        using var parser = new Parser(grammar);
        using var pattern = parser.Parse(template);
        if (pattern?.RootNode is not { HasError: false } root) return [];

        var nodes = root.NamedChildren.Where(n => !IsComment(n)).ToList();
        if (nodes.Count != 1 || nodes[0].Type != "function_definition" ||
            nodes[0].GetChildForField("body") is not { } body) return [];

        var statements = body.NamedChildren.Where(n => !IsComment(n)).ToList();
        if (statements.Count > 1 || body.Type is not ("compound_statement" or "block")) return [];
        var header = FunctionHeader(nodes[0], body);
        if (header.Count == 0) return [];

        using var tree = parser.Parse(submission);
        if (tree?.RootNode is not { HasError: false } input) return [];

        // Tên hàm, danh sách tham số và các token khác của khai báo phải khớp duy nhất.
        var matches = new List<(Token First, Token Last)>();
        foreach (var fn in input.NamedChildren)
        {
            if (fn.Type != "function_definition" || fn.GetChildForField("body") is not { } target) continue;
            var actual = FunctionHeader(fn, target);
            if (!SameTokens(header, actual)) continue;
            if (matches.Count != 0 || target.Type != body.Type) return [];

            Token? close = null;
            if (target.Type == "compound_statement")
            {
                var children = target.Children;
                if (children.Count < 2 || children[0].Type != "{" || children[^1].Type != "}" ||
                    NodeTokens(children[^1]) is not [var closingBrace]) return [];
                AddLeaf(children[0], actual);
                close = closingBrace;
            }
            matches.Add((actual[0], actual[^1]));

            if (statements.Count == 1)
            {
                var statement = statements[0];
                var expected = NodeTokens(statement);
                // Chỉ xét con trực tiếp của thân hàm, tránh che return bên trong if.
                var found = target.NamedChildren.Where(n => n.Type == statement.Type)
                    .Select(NodeTokens).Where(tokens => SameTokens(expected, tokens)).Take(2).ToList();
                // Python cho phép thay pass bằng toàn bộ phần thân do sinh viên viết.
                if (found.Count == 1 && expected.Count > 0)
                    matches.Add((found[0][0], found[0][^1]));
                else if (found.Count != 0 || statement.Type != "pass_statement")
                    return [];
            }

            if (close != null) matches.Add((close, close));
        }
        return matches;
    }

    private static List<Token> FunctionHeader(Node function, Node body)
    {
        var tokens = new List<Token>();
        foreach (var child in function.Children)
        {
            if (child.Id == body.Id) break;
            Collect(child, tokens);
        }
        return tokens;
    }

    private static List<Token> NodeTokens(Node node)
    {
        var tokens = new List<Token>();
        Collect(node, tokens);
        return tokens;
    }

    private static bool SameTokens(List<Token> a, List<Token> b) =>
        a.Count == b.Count && a.Zip(b).All(p => p.First.Type == p.Second.Type && p.First.Text == p.Second.Text);

    private static void Collect(Node node, List<Token> tokens)
    {
        if (IsComment(node))
        {
            return;
        }

        var children = node.Children;
        if (children.Count == 0)
        {
            AddLeaf(node, tokens);
            return;
        }

        foreach (var child in children)
        {
            Collect(child, tokens);
        }
    }

    private static void AddLeaf(Node node, List<Token> tokens)
    {
        var text = node.Text;
        if (node.IsMissing || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var type = node.Type.Contains("identifier", StringComparison.Ordinal) ? IdentifierType : node.Type;
        tokens.Add(new Token(type, text,
            node.StartPosition.Row + 1, node.StartPosition.Column,
            node.EndPosition.Row + 1, node.EndPosition.Column));
    }

    private static bool IsComment(Node node) => node.Type.Contains("comment", StringComparison.Ordinal);

    internal static Language LoadLanguage(string language)
    {
        var name = ToGrammarName(language);
        // C# là trường hợp đặc biệt: file native dùng "c-sharp", hàm dùng "c_sharp".
        return name == "C#" ? new Language("tree-sitter-c-sharp", "tree_sitter_c_sharp") : new Language(name);
    }

    private static string ToGrammarName(string language) => language.Trim().ToLowerInvariant() switch
    {
        "python" or "py" => "Python",
        "java" => "Java",
        "c#" or "csharp" or "cs" => "C#",
        "c" => "C",
        "c++" or "cpp" => "Cpp",
        "javascript" or "js" => "JavaScript",
        "typescript" or "ts" => "TypeScript",
        "go" => "Go",
        "php" => "Php",
        "ruby" or "rb" => "Ruby",
        "rust" or "rs" => "Rust",
        _ => throw new NotSupportedException($"Chưa hỗ trợ ngôn ngữ: {language}")
    };
}
