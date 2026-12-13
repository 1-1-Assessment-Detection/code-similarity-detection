using CodeSimilarity.CodeTokenizer;
using CodeSimilarity.Helper;

namespace CodeSimilarity.Matching;

/// <summary>Loại trùng: Exact = giống từng token (chỉ khác comment/định dạng); RenamedOnly = chỉ khác tên biến/hàm.</summary>
public enum IdenticalKind { Exact, RenamedOnly }

/// <summary>Một nhóm từ 2 bài trở lên giống hệt nhau. Điểm trùng của cả nhóm là 100%.</summary>
public record IdenticalGroup(IdenticalKind Kind, List<string> SubmissionIds);

/// <summary>
/// Lọc nhanh các bài trùng 100% bằng mã băm, không cần so từng cặp. Nên đưa vào token của code đã che template.
/// Mỗi nhóm chỉ cần đưa một bài đại diện vào bước so sánh tiếp theo, các bài còn lại dùng chung kết quả.
/// </summary>
public static class IdenticalGroupFinder
{
    /// <summary>Bài ngắn hơn số token này không xét, vì viết trùng tình cờ là chuyện bình thường.</summary>
    public const int MinTokens = 20;

    public static List<IdenticalGroup> Find(IReadOnlyDictionary<string, IReadOnlyList<Token>> submissions, int minTokens = MinTokens)
    {
        var eligible = submissions.Where(s => s.Value.Count >= minTokens).ToList();

        return eligible
            .GroupBy(s => ContentHasher.Hash(s.Value))   // tên biến/hàm đã chuẩn hóa thành "ID"
            .Where(g => g.Count() > 1)
            .Select(g =>
            {
                // Nếu mọi bài trong nhóm giống nhau cả về tên thật thì là Exact, ngược lại chỉ đổi tên.
                var sameNames = g.Select(s => ContentHasher.Hash(string.Join('\u0001', s.Value.Select(t => t.Text)))).Distinct().Count() == 1;
                return new IdenticalGroup(sameNames ? IdenticalKind.Exact : IdenticalKind.RenamedOnly, g.Select(s => s.Key).ToList());
            })
            .ToList();
    }
}
