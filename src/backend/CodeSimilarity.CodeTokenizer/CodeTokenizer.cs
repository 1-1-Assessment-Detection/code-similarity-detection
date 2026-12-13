using TreeSitter;

namespace CodeSimilarity.CodeTokenizer;

/// <summary>
/// Tách nội dung 1 file bài nộp thành danh sách token bằng Tree-sitter.
/// Bỏ comment, bỏ khoảng trắng, chuẩn hoá mọi tên (biến/hàm/class...) thành "ID".
/// </summary>
public static class CodeTokenizer
{
    public const string IdentifierType = "ID";

    public static List<Token> Tokenize(string sourceCode, string language)
    {
        using var tsLanguage = LoadLanguage(language);
        using var parser = new Parser(tsLanguage);
        using var tree = parser.Parse(sourceCode);

        var tokens = new List<Token>();
        if (tree?.RootNode is { } root)
        {
            Collect(root, tokens);
        }
        return tokens;
    }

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
