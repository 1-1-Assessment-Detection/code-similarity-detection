using System.Security.Cryptography;
using System.Text;
using CodeSimilarity.CodeTokenizer;

namespace CodeSimilarity.Helper;

/// <summary>
/// Băm nội dung bài nộp để tìm nhanh các bài giống nhau 100%.
/// Nên đưa vào code đã che template và đã xóa comment.
/// Mọi khoảng trắng/xuống dòng bị bỏ qua khi băm, nên khác thụt lề hay dòng trống vẫn cho cùng mã băm.
/// </summary>
public static class ContentHasher
{
    /// <summary>Trả về mã băm SHA-256 (chuỗi hex 64 ký tự).</summary>
    public static string Hash(string content)
    {
        var sb = new StringBuilder(content?.Length ?? 0);
        foreach (var c in content ?? "")
        {
            if (!char.IsWhiteSpace(c)) sb.Append(c);
        }

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexStringLower(bytes);
    }

    /// <summary>
    /// Băm chuỗi token của bài nộp. Tên biến/hàm/class đã được chuẩn hóa thành "ID" nên bài đổi tên vẫn ra cùng mã.
    /// Khoảng trắng, xuống dòng, comment không ảnh hưởng vì không nằm trong token.
    /// </summary>
    public static string Hash(IEnumerable<Token> tokens)
    {
        var sb = new StringBuilder();
        foreach (var t in tokens)
        {
            // Tên đã chuẩn hóa thì dùng Type ("ID"), còn lại dùng nội dung gốc. \u001F ngăn hai token dính vào nhau.
            sb.Append(t.Type == CodeTokenizer.CodeTokenizer.IdentifierType ? t.Type : t.Text).Append('\u001F');
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }

    /// <summary>Giống bản băm text nhưng nhận (id bài nộp -> token), nhóm theo mã băm token.</summary>
    public static Dictionary<string, List<string>> FindDuplicateGroups(IEnumerable<KeyValuePair<string, IReadOnlyList<Token>>> submissions)
    {
        return submissions
            .GroupBy(s => Hash(s.Value), s => s.Key)
            .Where(g => g.Count() > 1)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    /// <summary>
    /// Nhận (id bài nộp -> nội dung), trả về các nhóm bài trùng 100% (mỗi nhóm có từ 2 bài trở lên).
    /// Key của kết quả là mã băm chung của nhóm.
    /// </summary>
    public static Dictionary<string, List<string>> FindDuplicateGroups(IEnumerable<KeyValuePair<string, string>> submissions)
    {
        return submissions
            .GroupBy(s => Hash(s.Value), s => s.Key)
            .Where(g => g.Count() > 1)
            .ToDictionary(g => g.Key, g => g.ToList());
    }
}
