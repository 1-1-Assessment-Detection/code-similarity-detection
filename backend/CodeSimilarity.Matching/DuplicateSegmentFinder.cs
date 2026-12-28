using CodeSimilarity.CodeTokenizer;

namespace CodeSimilarity.Matching;

/// <summary>Một khoảng trong bài nộp. Dòng bắt đầu từ 1, cột bắt đầu từ 0; điểm kết thúc nằm ngay sau ký tự cuối.</summary>
public record CodeSpan(int StartLine, int StartColumn, int EndLine, int EndColumn);

/// <summary>Một đoạn trùng giữa hai bài: vị trí trong bài A, vị trí tương ứng trong bài B và số token trùng.</summary>
public record DuplicateSegment(CodeSpan A, CodeSpan B, int TokenCount);

/// <summary>
/// Tìm các đoạn trùng giữa hai bài và trả về tọa độ dòng/cột chính xác để hiển thị (Side-by-Side).
/// Nên đưa vào token của code đã che template, nếu không phần template sẽ bị tính là đoạn trùng.
/// Đoạn trùng không cần đúng thứ tự (bài B đảo vị trí hàm vẫn bắt được). Tên biến/hàm đổi khác nhau vẫn khớp
/// vì đã được chuẩn hóa thành "ID".
/// </summary>
public static class DuplicateSegmentFinder
{
    /// <summary>Đoạn trùng phải dài ít nhất bấy nhiêu token mới được báo, để tránh các đoạn ngắn trùng ngẫu nhiên.</summary>
    public const int MinSegmentTokens = 8;

    public static List<DuplicateSegment> Find(IReadOnlyList<Token> a, IReadOnlyList<Token> b, int minTokens = MinSegmentTokens)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minTokens);

        var keysA = a.Select(Key).ToArray();
        var keysB = b.Select(Key).ToArray();
        var usedA = new bool[a.Count];
        var usedB = new bool[b.Count];
        var found = new List<(int A, int B, int Len)>();

        // Mỗi vòng lấy đoạn trùng dài nhất trong số token chưa dùng, đánh dấu rồi lặp tiếp
        // cho đến khi không còn đoạn nào đủ dài (mỗi token chỉ thuộc tối đa một đoạn).
        while (true)
        {
            var best = LongestCommonRun(keysA, keysB, usedA, usedB);
            if (best.Len < minTokens) break;

            for (var k = 0; k < best.Len; k++)
            {
                usedA[best.A + k] = true;
                usedB[best.B + k] = true;
            }
            found.Add(best);
        }

        return found
            .OrderBy(f => f.A)
            .Select(f => new DuplicateSegment(Span(a, f.A, f.Len), Span(b, f.B, f.Len), f.Len))
            .ToList();
    }

    private static string Key(Token t) => t.Type == CodeTokenizer.CodeTokenizer.IdentifierType ? t.Type : t.Text;

    private static CodeSpan Span(IReadOnlyList<Token> tokens, int start, int len)
    {
        var first = tokens[start];
        var last = tokens[start + len - 1];
        return new CodeSpan(first.Line, first.Column, last.EndLine, last.EndColumn);
    }

    private static (int A, int B, int Len) LongestCommonRun(string[] a, string[] b, bool[] usedA, bool[] usedB)
    {
        var best = (A: -1, B: -1, Len: 0);
        var prev = new int[b.Length + 1];
        var curr = new int[b.Length + 1];

        for (var i = 0; i < a.Length; i++)
        {
            for (var j = 0; j < b.Length; j++)
            {
                if (!usedA[i] && !usedB[j] && a[i] == b[j])
                {
                    curr[j + 1] = prev[j] + 1;
                    if (curr[j + 1] > best.Len)
                    {
                        best = (i - curr[j + 1] + 1, j - curr[j + 1] + 1, curr[j + 1]);
                    }
                }
                else
                {
                    curr[j + 1] = 0;
                }
            }
            (prev, curr) = (curr, prev);
            Array.Clear(curr);
        }
        return best;
    }
}
