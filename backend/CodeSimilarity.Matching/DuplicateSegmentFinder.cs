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
    private const int SeedK = 4;
    private const int SeedW = 4;
    private readonly record struct Run(int A, int B, int Length);

    public static List<DuplicateSegment> Find(IReadOnlyList<Token> a, IReadOnlyList<Token> b, int minTokens = MinSegmentTokens)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minTokens);
        if (Math.Min(a.Count, b.Count) < minTokens) return [];
        // Dưới K + W - 1, một đoạn trùng chưa chắc có fingerprint chung.
        if (minTokens < SeedK + SeedW - 1 || (long)a.Count * b.Count <= 256)
            return FindReference(a, b, minTokens);

        var left = a.Select(Key).ToArray();
        var right = b.Select(Key).ToArray();
        if (left.AsSpan().SequenceEqual(right))
            return [new DuplicateSegment(Span(a, 0, a.Count), Span(b, 0, b.Count), a.Count)];

        var index = WinnowingMatcher.GetFingerprints(b, SeedK, SeedW).ToLookup(f => f.Hash, f => f.TokenIndex);
        var ends = new Dictionary<int, int>();
        var runs = new PriorityQueue<Run, (int, int, int)>();
        void Offer(int i, int j, int length)
        {
            if (length >= minTokens) runs.Enqueue(new(i, j, length), (-length, i, j));
        }
        long limit = 4L * ((long)a.Count + b.Count);
        foreach (var seed in WinnowingMatcher.GetFingerprints(a, SeedK, SeedW))
        foreach (int j in index[seed.Hash])
        {
            int i = seed.TokenIndex;
            int diagonal = i - j;
            if (i < ends.GetValueOrDefault(diagonal)) continue;
            if (!left.AsSpan(i, SeedK).SequenceEqual(right.AsSpan(j, SeedK))) continue;
            int start = i, end = i + SeedK;
            while (start > 0 && start > diagonal && left[start - 1] == right[start - diagonal - 1]) start--;
            while (end < left.Length && end - diagonal < right.Length && left[end] == right[end - diagonal]) end++;
            ends[diagonal] = end;
            Offer(start, start - diagonal, end - start);
            // Mã lặp dày đặc có thể sinh số đoạn bậc hai. Dùng bản ít bộ nhớ khi đó.
            if (runs.Count > limit) return FindReference(a, b, minTokens);
        }

        var usedA = new bool[a.Count];
        var usedB = new bool[b.Count];
        var found = new List<Run>();
        while (runs.TryDequeue(out var run, out _))
        {
            // Khi đoạn dài hơn đã chiếm một phần, đưa từng phần còn lại vào hàng đợi.
            int start = 0;
            for (int k = 0; k < run.Length; k++)
            {
                if (!usedA[run.A + k] && !usedB[run.B + k]) continue;
                Offer(run.A + start, run.B + start, k - start);
                start = k + 1;
            }
            if (start > 0)
            {
                Offer(run.A + start, run.B + start, run.Length - start);
                if (runs.Count > limit) return FindReference(a, b, minTokens);
                continue;
            }
            Array.Fill(usedA, true, run.A, run.Length);
            Array.Fill(usedB, true, run.B, run.Length);
            found.Add(run);
            if (run.Length == Math.Min(a.Count, b.Count)) break;
        }
        return found.OrderBy(r => r.A).Select(r => new DuplicateSegment(
            Span(a, r.A, r.Length), Span(b, r.B, r.Length), r.Length)).ToList();
    }

    internal static List<DuplicateSegment> FindReference(IReadOnlyList<Token> a, IReadOnlyList<Token> b,
        int minTokens = MinSegmentTokens)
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
