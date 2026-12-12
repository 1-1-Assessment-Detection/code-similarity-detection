using TreeSitter;

namespace CodeSimilarity.CodeTokenizer;

/// <summary>
/// Một "ứng viên" để AI chọn: một câu lệnh, hoặc phần đầu (header) của class/hàm/vòng lặp (không gồm thân).
/// Tọa độ do Tree-sitter cung cấp. Dòng bắt đầu từ 1, cột từ 0; điểm kết thúc nằm ngay sau ký tự cuối.
/// </summary>
public record Candidate(string Id, string Text, int Line, int Column, int EndLine, int EndColumn);

/// <summary>
/// Chia bài nộp thành các ứng viên bằng Tree-sitter. AI chỉ được trả về ID của ứng viên,
/// còn tọa độ luôn lấy lại từ đây (AI không tự bịa được tọa độ).
/// </summary>
public static class CandidateExtractor
{
    public static List<Candidate> Extract(string sourceCode, string language)
    {
        using var tsLanguage = CodeTokenizer.LoadLanguage(language);
        using var parser = new Parser(tsLanguage);
        using var tree = parser.Parse(sourceCode);

        var lines = sourceCode.Replace("\r\n", "\n").Split('\n');
        var candidates = new List<Candidate>();
        if (tree?.RootNode is { } root)
        {
            VisitStatements(root, lines, candidates);
        }
        return candidates;
    }

    // Duyệt các câu lệnh con trực tiếp của `container` (root hoặc thân khối).
    private static void VisitStatements(Node container, string[] lines, List<Candidate> output)
    {
        foreach (var node in container.NamedChildren)
        {
            if (node.Type.Contains("comment", StringComparison.Ordinal))
            {
                continue;
            }

            var body = node.GetChildForField("body");
            if (body is { } b)
            {
                // class/hàm/vòng lặp: ứng viên là phần đầu, rồi duyệt tiếp vào thân.
                AddHeader(node, b, lines, output);
                VisitStatements(b, lines, output);
            }
            else if (node.Type == "decorated_definition")
            {
                VisitStatements(node, lines, output);
            }
            else
            {
                Add(node.StartPosition, node.EndPosition, lines, output);
            }
        }
    }

    private static void AddHeader(Node node, Node body, string[] lines, List<Candidate> output)
    {
        // Điểm kết thúc = cuối token cuối cùng (không phải comment) đứng trước thân.
        Node? last = null;
        foreach (var child in node.Children)
        {
            if (child.Id == body.Id)
            {
                break;
            }
            if (!child.Type.Contains("comment", StringComparison.Ordinal))
            {
                last = child;
            }
        }
        Add(node.StartPosition, (last ?? node).EndPosition, lines, output);
    }

    private static void Add(Point start, Point end, string[] lines, List<Candidate> output)
    {
        output.Add(new Candidate(
            $"C{output.Count + 1}",
            Slice(lines, start, end),
            start.Row + 1, start.Column,
            end.Row + 1, end.Column));
    }

    private static string Slice(string[] lines, Point start, Point end)
    {
        var parts = new List<string>();
        for (var row = start.Row; row <= end.Row && row < lines.Length; row++)
        {
            var line = lines[row];
            var from = row == start.Row ? Math.Min(start.Column, line.Length) : 0;
            var to = row == end.Row ? Math.Min(end.Column, line.Length) : line.Length;
            parts.Add(line[from..Math.Max(from, to)]);
        }
        return string.Join("\n", parts);
    }
}
