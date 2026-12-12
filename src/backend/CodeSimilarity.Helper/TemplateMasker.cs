namespace CodeSimilarity.Helper;

/// <summary>Khoảng dòng 1-based, gồm cả hai đầu (khớp from_line/to_line của API).</summary>
public readonly record struct LineRange(int FromLine, int ToLine);

/// <summary>
/// Che phần code template trong bài nộp theo tọa độ dòng (do thuật toán hoặc AI xác định).
/// Dòng bị che chỉ bị xóa nội dung, KHÔNG xóa dòng, nên số dòng gốc không đổi (ràng buộc HLD).
/// </summary>
public static class TemplateMasker
{
    public static string Mask(string sourceCode, IEnumerable<LineRange> templateRanges)
    {
        if (string.IsNullOrEmpty(sourceCode)) return sourceCode;

        var ranges = templateRanges.ToList();
        if (ranges.Count == 0) return sourceCode;

        // Tách theo \n, giữ nguyên \r ở cuối dòng để không đổi kiểu xuống dòng.
        var lines = sourceCode.Split('\n');

        foreach (var range in ranges)
        {
            // Kẹp vào [1, số dòng]; khoảng sai (from > to) thì bỏ qua.
            var from = Math.Max(range.FromLine, 1);
            var to = Math.Min(range.ToLine, lines.Length);

            for (var line = from; line <= to; line++)
            {
                lines[line - 1] = lines[line - 1].EndsWith('\r') ? "\r" : "";
            }
        }

        return string.Join('\n', lines);
    }
}
