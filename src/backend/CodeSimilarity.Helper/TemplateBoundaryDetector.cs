using CodeSimilarity.CodeTokenizer;

namespace CodeSimilarity.Helper;

public static class TemplateBoundaryDetector
{
    // Một đoạn khớp phẳng có thể bắt đầu từ dấu } của khối con do sinh viên viết.
    // Trong các khai báo có thân, chỉ dùng các biên đã đối chiếu đúng cấp trên cây.
    public static void Apply(TokenizedSource template, TokenizedSource submission, bool[] masked)
    {
        var otherTypes = template.Boundaries.Where(n => n.Body == null).Select(n => n.Type).ToHashSet();
        foreach (var node in submission.Boundaries)
            if (node.Body != null || !otherTypes.Contains(node.Type))
                Array.Clear(masked, node.Start, node.End - node.Start + 1);

        Match(template.Boundaries, submission.Boundaries, true);
        // Chỉ bổ sung using ngắn khi đã nhận diện được khung của đề.
        if (submission.Boundaries.Any(n => n.Body != null && masked[n.Start]))
            Match(template.Boundaries.Where(n => n.Type == "using_declaration").ToList(),
                submission.Boundaries, false);

        void Match(List<SyntaxBoundary> expected, List<SyntaxBoundary> actual, bool root)
        {
            foreach (var pattern in expected)
            {
                if (root && pattern.Body == null) continue;
                var matches = actual.Where(n => SameHeader(pattern, n, submission)).Take(2).ToList();
                if (matches.Count != 1 || expected.Count(n => SameHeader(pattern, n, template)) != 1)
                    continue;

                var target = matches[0];
                if (pattern.Body == null || target.Body == null ||
                    SameTokens(pattern.Start, pattern.End, target.Start, target.End, submission))
                {
                    Array.Fill(masked, true, target.Start, target.End - target.Start + 1);
                    continue;
                }

                var body = target.Body;
                Match(pattern.Body.Members, body.Members, false);
                // Hàm độc lập không có class bao quanh để xác nhận khi lệnh mẫu bị thay đổi.
                if (root && expected.Count == 1 && pattern.Type == "function_definition" &&
                    pattern.Body.Members.Count == 1 &&
                    !masked.AsSpan(body.OpenBrace + 1, body.CloseBrace - body.OpenBrace - 1).Contains(true))
                    continue;

                Array.Fill(masked, true, target.Start, body.OpenBrace - target.Start + 1);
                masked[body.CloseBrace] = true;
                if (pattern.End > pattern.Body.CloseBrace && target.End > body.CloseBrace &&
                    template.Tokens[pattern.End].Text == ";" && submission.Tokens[target.End].Text == ";")
                    masked[target.End] = true;
            }
        }

        bool SameHeader(SyntaxBoundary pattern, SyntaxBoundary node, TokenizedSource source)
        {
            if (pattern.Type != node.Type || (pattern.Body == null) != (node.Body == null)) return false;
            return SameTokens(pattern.Start, pattern.Body?.OpenBrace ?? pattern.End,
                node.Start, node.Body?.OpenBrace ?? node.End, source);
        }

        bool SameTokens(int start, int end, int other, int last, TokenizedSource source)
        {
            if (end - start != last - other) return false;
            for (var i = 0; i <= end - start; i++)
            {
                var a = template.Tokens[start + i];
                var b = source.Tokens[other + i];
                if (a.Type != b.Type || a.Text != b.Text) return false;
            }
            return true;
        }
    }
}
