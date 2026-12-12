namespace CodeSimilarity.Helper;

/// <summary>
/// Vùng cần che. Dòng bắt đầu từ 1, cột bắt đầu từ 0; điểm kết thúc nằm ngay sau ký tự cuối.
/// Cùng hệ tọa độ với TemplateRegion (Matching) và CoveredRegion (AIHarness).
/// </summary>
public readonly record struct MaskRegion(int StartLine, int StartColumn, int EndLine, int EndColumn);

/// <summary>
/// Che phần code template trong bài nộp theo tọa độ dòng/cột (do thuật toán hoặc AI xác định).
/// Ký tự trong vùng được thay bằng khoảng trắng, còn ký tự xuống dòng giữ nguyên, nên số dòng
/// và vị trí cột của phần code còn lại không đổi (ràng buộc HLD).
/// </summary>
public static class TemplateMasker
{
    public static string Mask(string sourceCode, IEnumerable<MaskRegion> regions)
    {
        if (string.IsNullOrEmpty(sourceCode)) return sourceCode;

        var list = regions.ToList();
        if (list.Count == 0) return sourceCode;

        // Tách theo \n, giữ \r ở cuối dòng để không đổi kiểu xuống dòng.
        var lines = sourceCode.Split('\n').Select(l => l.ToCharArray()).ToArray();

        foreach (var r in list)
        {
            var firstLine = Math.Max(r.StartLine, 1);
            var lastLine = Math.Min(r.EndLine, lines.Length);

            for (var line = firstLine; line <= lastLine; line++)
            {
                var chars = lines[line - 1];
                var contentLength = chars.Length > 0 && chars[^1] == '\r' ? chars.Length - 1 : chars.Length;

                var from = line == r.StartLine ? Math.Max(r.StartColumn, 0) : 0;
                var to = line == r.EndLine ? Math.Min(r.EndColumn, contentLength) : contentLength;

                for (var c = from; c < to; c++) chars[c] = ' ';
            }
        }

        return string.Join('\n', lines.Select(l => new string(l)));
    }
}
