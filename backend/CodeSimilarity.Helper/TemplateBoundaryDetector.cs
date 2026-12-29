using CodeSimilarity.CodeTokenizer;

namespace CodeSimilarity.Helper;

public static class TemplateBoundaryDetector
{
    /// <summary>
    /// Cập nhật mảng masked tại chỗ. Đầu vào là các token giống mẫu, đầu ra chỉ giữ các
    /// vùng được phép che sau khi kiểm tra cấu trúc và phạm vi của khai báo.
    /// </summary>
    public static void Apply(TokenizedSource template, TokenizedSource submission, bool[] masked)
    {
        // Chỉ sao chép khi cần phục hồi. Sau khi xóa đánh dấu tạm, vẫn còn bằng chứng từ TokenMatcher.
        var tokenMatches = submission.HasSyntaxError ? (bool[])masked.Clone() : null;
        if (tokenMatches != null && submission.Boundaries.All(n => n.Body == null))
        {
            Array.Clear(masked);
            TryRecoverBoundary(tokenMatches);
            return;
        }

        var otherTypes = template.Boundaries.Where(n => n.Body == null).Select(n => n.Type).ToHashSet();
        foreach (var node in submission.Boundaries)
            if (node.Body != null || !otherTypes.Contains(node.Type))
                Array.Clear(masked, node.Start, node.End - node.Start + 1);

        Match(template.Boundaries, submission.Boundaries, true);
        // Chỉ bổ sung using ngắn khi đã nhận diện được khung của đề.
        if (submission.Boundaries.Any(n => n.Body != null && masked[n.Start]))
            Match(template.Boundaries.Where(n => n.Type == "using_declaration").ToList(),
                submission.Boundaries, false);

        // Khi ERROR thay cho node hàm, chỉ phục hồi mẫu một hàm, một lệnh với khai báo ở đầu bài.
        // Nếu thiếu bằng chứng, để trống masked để pipeline vẫn có thể nhờ AI tìm template.
        void TryRecoverBoundary(bool[] evidence)
        {
            if (template.Boundaries is not [{ Type: "function_definition", Start: 0,
                Body: { Members: [var statement] } frame }] ||
                !submission.ErrorRanges.Any(r => r.Start == 0 && r.Count > 0) ||
                submission.Tokens.Count <= frame.OpenBrace ||
                !SameTokens(0, frame.OpenBrace, 0, frame.OpenBrace, submission) ||
                evidence.AsSpan(0, frame.OpenBrace).Contains(false)) return;

            // Đòi hỏi đúng một lệnh nguyên vẹn. Hai bản sao không đủ để biết bản nào thuộc đề.
            var found = submission.Boundaries.Where(n => n.Start > frame.OpenBrace &&
                n.Type == statement.Type && SameTokens(statement.Start, statement.End, n.Start, n.End, submission))
                .Take(2).ToList();
            if (found is not [var target] ||
                evidence.AsSpan(target.Start, target.End - target.Start + 1).Contains(false)) return;

            // Không suy đoán dấu đóng ngoài cùng, kể cả khi TokenMatcher khớp cả dấu đó.
            Array.Fill(masked, true, 0, frame.OpenBrace + 1);
            Array.Fill(masked, true, target.Start, target.End - target.Start + 1);
        }

        // Chỉ đi qua namespace lồng nhau. Hàm trong class, struct hoặc lambda có phạm vi riêng.
        IEnumerable<SyntaxBoundary> NamespaceFunctions(List<SyntaxBoundary> nodes)
        {
            foreach (var node in nodes)
            {
                if (node.Type != "namespace_definition" || node.Body == null) continue;
                foreach (var member in node.Body.Members)
                    if (member.Type == "function_definition") yield return member;
                foreach (var function in NamespaceFunctions(node.Body.Members))
                    yield return function;
            }
        }

        // Khi đổi phạm vi, chữ ký trùng chưa đủ. Mỗi lệnh mẫu phải khớp duy nhất, đúng thứ tự
        // và nằm trực tiếp trong thân hàm. Kiểm tra xong mới cho phép Match thay đổi masked.
        bool HasTemplateBody(SyntaxBody pattern, SyntaxBody target)
        {
            var previous = target.OpenBrace;
            foreach (var statement in pattern.Members)
            {
                var found = target.Members.Where(n => n.Type == statement.Type &&
                    SameTokens(statement.Start, statement.End, n.Start, n.End, submission)).Take(2).ToList();
                if (found is not [var member] || member.Start <= previous) return false;
                previous = member.End;
            }
            return true;
        }

        // Đối chiếu từng khai báo rồi duyệt các lệnh con trong đúng phạm vi đã xác nhận.
        void Match(List<SyntaxBoundary> expected, List<SyntaxBoundary> actual, bool root)
        {
            foreach (var pattern in expected)
            {
                if (root && pattern.Body == null) continue;
                var matches = actual.Where(n => SameHeader(pattern, n, submission)).Take(2).ToList();
                // Ưu tiên hàm cùng cấp. Dừng khi thấy ứng viên thứ hai vì không thể chọn duy nhất.
                if (root && matches.Count == 0 && pattern.Type == "function_definition" &&
                    pattern.Body is { Members.Count: > 0 } expectedBody)
                {
                    matches = NamespaceFunctions(actual).Where(n => SameHeader(pattern, n, submission))
                        .Take(2).ToList();
                    if (matches is not [{ Body: { } actualBody }] || !HasTemplateBody(expectedBody, actualBody))
                        continue;
                }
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
                // Thiếu ngoặc đóng: cần cả bằng chứng token ở đầu hàm và nội dung mẫu để đối chiếu.
                if (body.CloseBrace == null &&
                    (pattern.Body.Members.Count == 0 || tokenMatches == null || !tokenMatches[target.Start]))
                    continue;
                Match(pattern.Body.Members, body.Members, false);
                // Hàm độc lập không có class bao quanh để xác nhận khi lệnh mẫu bị thay đổi.
                if (root && expected.Count == 1 && pattern.Type == "function_definition" &&
                    pattern.Body.Members.Count == 1 &&
                    !masked.AsSpan(body.OpenBrace + 1, target.End - body.OpenBrace).Contains(true))
                    continue;

                Array.Fill(masked, true, target.Start, body.OpenBrace - target.Start + 1);
                // Không lấy dấu đóng của khối con thay cho dấu đóng hàm bị thiếu.
                if (body.CloseBrace is not int close) continue;
                masked[close] = true;
                if (pattern.End > pattern.Body.CloseBrace && target.End > close &&
                    template.Tokens[pattern.End].Text == ";" && submission.Tokens[target.End].Text == ";")
                    masked[target.End] = true;
            }
        }

        // Với khai báo chỉ so đến dấu mở thân. Với lệnh đơn phải so toàn bộ lệnh.
        bool SameHeader(SyntaxBoundary pattern, SyntaxBoundary node, TokenizedSource source)
        {
            if (pattern.Type != node.Type || (pattern.Body == null) != (node.Body == null)) return false;
            return SameTokens(pattern.Start, pattern.Body?.OpenBrace ?? pattern.End,
                node.Start, node.Body?.OpenBrace ?? node.End, source);
        }

        // So loại và nội dung từng token, bỏ qua vị trí dòng/cột do khác định dạng.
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
