using System.Security.Cryptography;
using System.Text;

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
