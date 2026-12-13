namespace CodeSimilarity.Helper;

public enum CommentSyntax
{
    /// <summary>C, C++, C#, Java, JS...: // và /* */</summary>
    CStyle,
    /// <summary>Python: # (chuỗi ba nháy như docstring được giữ nguyên vì là chuỗi, không phải comment)</summary>
    Python,
}

/// <summary>
/// Xóa toàn bộ comment khỏi code thô. Ký tự comment được thay bằng khoảng trắng, xuống dòng giữ nguyên,
/// nên số dòng và cột của code còn lại không đổi (cùng ràng buộc với TemplateMasker).
/// Dấu comment nằm trong chuỗi ký tự ("// không phải comment") được giữ nguyên.
/// </summary>
public static class CommentStripper
{
    public static string Strip(string sourceCode, CommentSyntax syntax)
    {
        if (string.IsNullOrEmpty(sourceCode)) return sourceCode;
        return syntax == CommentSyntax.Python ? StripPython(sourceCode) : StripCStyle(sourceCode);
    }

    /// <summary>Xử lý cả danh sách bài nộp, giữ nguyên thứ tự.</summary>
    public static List<string> Strip(IEnumerable<string> sourceCodes, CommentSyntax syntax)
        => sourceCodes.Select(s => Strip(s, syntax)).ToList();

    private static string StripCStyle(string src)
    {
        var chars = src.ToCharArray();
        var n = chars.Length;
        var i = 0;

        while (i < n)
        {
            var c = chars[i];

            if (c == '/' && i + 1 < n && chars[i + 1] == '/')
            {
                while (i < n && chars[i] != '\n') Blank(chars, i++);
            }
            else if (c == '/' && i + 1 < n && chars[i + 1] == '*')
            {
                Blank(chars, i++); Blank(chars, i++);
                while (i < n && !(chars[i] == '*' && i + 1 < n && chars[i + 1] == '/')) Blank(chars, i++);
                if (i < n) { Blank(chars, i++); Blank(chars, i++); }
            }
            else if (c == 'R' && i + 1 < n && chars[i + 1] == '"' && TryRawString(src, i + 1, out var end))
            {
                i = end; // raw string C++: R"delim( ... )delim"
            }
            else if (c == '"' || c == '\'')
            {
                i = SkipQuoted(chars, i, c);
            }
            else i++;
        }

        return new string(chars);
    }

    private static string StripPython(string src)
    {
        var chars = src.ToCharArray();
        var n = chars.Length;
        var i = 0;

        while (i < n)
        {
            var c = chars[i];

            if (c == '#')
            {
                while (i < n && chars[i] != '\n') Blank(chars, i++);
            }
            else if (c == '"' || c == '\'')
            {
                if (i + 2 < n && chars[i + 1] == c && chars[i + 2] == c)
                {
                    i += 3; // chuỗi ba nháy, có thể nhiều dòng
                    while (i < n && !(chars[i] == c && i + 2 < n && chars[i + 1] == c && chars[i + 2] == c))
                        i += chars[i] == '\\' ? 2 : 1;
                    i = Math.Min(i + 3, n);
                }
                else i = SkipQuoted(chars, i, c);
            }
            else i++;
        }

        return new string(chars);
    }

    // Bỏ qua chuỗi một dòng, tôn trọng ký tự escape. Trả về vị trí ngay sau dấu đóng.
    private static int SkipQuoted(char[] chars, int start, char quote)
    {
        var i = start + 1;
        while (i < chars.Length && chars[i] != quote && chars[i] != '\n')
            i += chars[i] == '\\' ? 2 : 1;
        return Math.Min(i + 1, chars.Length);
    }

    private static bool TryRawString(string src, int quotePos, out int end)
    {
        end = 0;
        var open = src.IndexOf('(', quotePos + 1);
        if (open < 0 || open - quotePos > 17) return false;

        var delim = src.Substring(quotePos + 1, open - quotePos - 1);
        if (delim.Any(ch => char.IsWhiteSpace(ch) || ch == ')' || ch == '\\')) return false;

        var close = src.IndexOf(")" + delim + "\"", open + 1, StringComparison.Ordinal);
        if (close < 0) return false;

        end = close + delim.Length + 2;
        return true;
    }

    private static void Blank(char[] chars, int i)
    {
        if (chars[i] != '\n' && chars[i] != '\r') chars[i] = ' ';
    }
}
