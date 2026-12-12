using CodeSimilarity.CodeTokenizer;

namespace CodeSimilarity.Matching;

/// <summary>
/// Tìm vùng template trong token của bài nộp.
/// </summary>
public static class TokenMatcher
{
    /// <summary>
    /// Tìm các vùng trong bài nộp trùng với template: token khớp liên tiếp, đúng thứ tự,
    /// trùng cả Type và Text (không xét vị trí). Trả về tọa độ chính xác (dòng/cột) của từng vùng
    /// để che trước khi so sánh. Các vùng không chồng lấn, sắp theo thứ tự xuất hiện.
    /// </summary>
    public static List<TemplateRegion> FindTemplateRegions(IReadOnlyList<Token> template, IReadOnlyList<Token> submission)
    {
        var regions = new List<TemplateRegion>();
        if (template.Count == 0)
        {
            return regions;
        }

        var i = 0;
        while (i <= submission.Count - template.Count)
        {
            if (IsMatchAt(template, submission, i))
            {
                var first = submission[i];
                var last = submission[i + template.Count - 1];
                regions.Add(new TemplateRegion(
                    i, i + template.Count - 1,
                    first.Line, first.Column,
                    last.EndLine, last.EndColumn));
                i += template.Count;
            }
            else
            {
                i++;
            }
        }
        return regions;
    }

    /// <summary>
    /// Đánh dấu từng token của bài nộp có thuộc vùng template hay không (cùng độ dài với submission).
    /// </summary>
    public static List<bool> MarkTemplateRegion(IReadOnlyList<Token> template, IReadOnlyList<Token> submission)
    {
        var marks = new List<bool>(new bool[submission.Count]);
        foreach (var r in FindTemplateRegions(template, submission))
        {
            for (var k = r.StartTokenIndex; k <= r.EndTokenIndex; k++)
            {
                marks[k] = true;
            }
        }
        return marks;
    }

    private static bool IsMatchAt(IReadOnlyList<Token> template, IReadOnlyList<Token> submission, int start)
    {
        for (var k = 0; k < template.Count; k++)
        {
            var s = submission[start + k];
            var t = template[k];
            if (s.Type != t.Type || s.Text != t.Text)
            {
                return false;
            }
        }
        return true;
    }
}
