using CodeSimilarity.CodeTokenizer;

namespace CodeSimilarity.Matching;

/// <summary>Một dấu vân tay: giá trị hash và vị trí token đầu của cụm token tạo ra nó.</summary>
public record Fingerprint(ulong Hash, int TokenIndex);

/// <summary>
/// Kết quả so sánh Winnowing giữa hai bài.
/// Jaccard: mức giống nhau chung. ContainmentA: bao nhiêu phần bài A nằm trong B (và ngược lại với ContainmentB).
/// SpansA/SpansB: các đoạn code bị nghi trùng (đã gộp các token liền nhau) để tô màu.
/// </summary>
public record WinnowingResult(
    double Jaccard, double ContainmentA, double ContainmentB, int SharedCount,
    List<CodeSpan> SpansA, List<CodeSpan> SpansB);

/// <summary>
/// So sánh hai bài bằng kỹ thuật Winnowing: cắt token thành các cụm K token, băm từng cụm,
/// rồi trượt cửa sổ W hash và chọn hash nhỏ nhất làm "dấu vân tay". Hai bài chia sẻ nhiều dấu vân tay thì giống nhau.
/// Tên biến/hàm đã được chuẩn hóa thành "ID" nên đổi tên không đánh lừa được. Nên đưa vào token của code đã che template.
/// </summary>
public static class WinnowingMatcher
{
    /// <summary>Số token trong mỗi cụm. Đoạn trùng phải dài ít nhất K token mới có thể bị phát hiện.</summary>
    public const int DefaultK = 5;

    /// <summary>Kích thước cửa sổ. Đoạn trùng dài từ W+K-1 token trở lên chắc chắn được phát hiện.</summary>
    public const int DefaultW = 4;

    /// <summary>Tính tập dấu vân tay của một bài (đã loại trùng vị trí, sắp theo vị trí).</summary>
    public static List<Fingerprint> GetFingerprints(IReadOnlyList<Token> tokens, int k = DefaultK, int w = DefaultW)
    {
        var result = new List<Fingerprint>();
        var hashes = KGramHashes(tokens, k);
        if (hashes.Length == 0)
        {
            return result;
        }

        var window = Math.Min(w, hashes.Length); // bài ngắn hơn một cửa sổ vẫn có 1 dấu vân tay
        var lastPos = -1;
        for (var start = 0; start + window <= hashes.Length; start++)
        {
            // Hash nhỏ nhất trong cửa sổ; hòa thì lấy bên phải nhất
            var minPos = start;
            for (var i = start + 1; i < start + window; i++)
            {
                if (hashes[i] <= hashes[minPos]) minPos = i;
            }

            if (minPos != lastPos)
            {
                result.Add(new Fingerprint(hashes[minPos], minPos));
                lastPos = minPos;
            }
        }
        return result;
    }

    /// <summary>Dữ liệu đã tính sẵn của một bài (dấu vân tay và tập hash) để so với nhiều bài khác mà không tính lại.</summary>
    public sealed class Profile
    {
        internal Profile(IReadOnlyList<Token> tokens, List<Fingerprint> fingerprints, int k)
        {
            Tokens = tokens;
            Fingerprints = fingerprints;
            K = k;
            Hashes = fingerprints.Select(f => f.Hash).ToHashSet();
            AllHashes = KGramHashes(tokens, k);
            AllHashSet = AllHashes.ToHashSet();
        }

        internal IReadOnlyList<Token> Tokens { get; }
        internal List<Fingerprint> Fingerprints { get; }
        internal HashSet<ulong> Hashes { get; }
        internal int K { get; }
        // Hash của mọi cụm K token (không chỉ dấu vân tay), dùng để xác định đúng ranh giới đoạn trùng khi tô màu
        internal ulong[] AllHashes { get; }
        internal HashSet<ulong> AllHashSet { get; }
    }

    /// <summary>Tính sẵn dữ liệu của một bài để dùng cho nhiều lần so sánh.</summary>
    public static Profile Prepare(IReadOnlyList<Token> tokens, int k = DefaultK, int w = DefaultW)
        => new(tokens, GetFingerprints(tokens, k, w), k);

    /// <summary>So sánh hai bài và trả về mức giống nhau cùng các đoạn nghi trùng.</summary>
    public static WinnowingResult Compare(IReadOnlyList<Token> a, IReadOnlyList<Token> b, int k = DefaultK, int w = DefaultW)
        => Compare(Prepare(a, k, w), Prepare(b, k, w));

    /// <summary>So sánh hai bài đã tính sẵn (phải cùng K).</summary>
    public static WinnowingResult Compare(Profile a, Profile b)
    {
        var shared = a.Hashes.Where(b.Hashes.Contains).ToHashSet();
        var union = a.Hashes.Count + b.Hashes.Count - shared.Count;

        return new WinnowingResult(
            union == 0 ? 0 : (double)shared.Count / union,
            a.Hashes.Count == 0 ? 0 : (double)shared.Count / a.Hashes.Count,
            b.Hashes.Count == 0 ? 0 : (double)shared.Count / b.Hashes.Count,
            shared.Count,
            shared.Count == 0 ? [] : ToSpans(a.Tokens, a.AllHashes, b.AllHashSet, a.K),
            shared.Count == 0 ? [] : ToSpans(b.Tokens, b.AllHashes, a.AllHashSet, b.K));
    }

    // Hash của từng cụm K token (FNV-1a 64 bit, ổn định giữa các lần chạy).
    private static ulong[] KGramHashes(IReadOnlyList<Token> tokens, int k)
    {
        var count = tokens.Count - k + 1;
        if (k <= 0 || count <= 0)
        {
            return [];
        }

        var keys = tokens.Select(Key).ToArray();
        var hashes = new ulong[count];
        for (var i = 0; i < count; i++)
        {
            var h = 14695981039346656037UL;
            for (var j = i; j < i + k; j++)
            {
                foreach (var c in keys[j])
                {
                    h = (h ^ c) * 1099511628211UL;
                }
                h = (h ^ 0x1F) * 1099511628211UL; // ký tự phân cách để "ab c" khác "a bc"
            }
            hashes[i] = h;
        }
        return hashes;
    }

    private static string Key(Token t) => t.Type == CodeTokenizer.CodeTokenizer.IdentifierType ? t.Type : t.Text;

    // Mọi cụm K token của bài này có mặt ở bài kia -> token được phủ -> gộp token liền nhau thành đoạn để tô màu.
    // Dùng toàn bộ cụm (không chỉ dấu vân tay) để đoạn trùng được khoanh đủ từ đầu đến cuối.
    private static List<CodeSpan> ToSpans(IReadOnlyList<Token> tokens, ulong[] allHashes, HashSet<ulong> otherHashes, int k)
    {
        var covered = new bool[tokens.Count];
        for (var i = 0; i < allHashes.Length; i++)
        {
            if (!otherHashes.Contains(allHashes[i])) continue;
            for (var t = i; t < i + k; t++) covered[t] = true;
        }

        var spans = new List<CodeSpan>();
        for (var i = 0; i < covered.Length; i++)
        {
            if (!covered[i]) continue;
            var j = i;
            while (j + 1 < covered.Length && covered[j + 1]) j++;
            spans.Add(new CodeSpan(tokens[i].Line, tokens[i].Column, tokens[j].EndLine, tokens[j].EndColumn));
            i = j;
        }
        return spans;
    }
}
