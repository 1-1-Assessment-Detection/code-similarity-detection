using CodeSimilarity.CodeTokenizer;

namespace CodeSimilarity.Matching;

/// <summary>
/// Tìm vùng template trong token của bài nộp.
/// </summary>
public static class TokenMatcher
{
    /// <summary>Một đoạn khớp liên tiếp phải dài ít nhất bấy nhiêu token (hoặc bằng độ dài template nếu template ngắn hơn).</summary>
    public const int MinChunkTokens = 8;

    /// <summary>Tổng số token khớp phải chiếm ít nhất tỉ lệ này của template, nếu không coi như không tìm thấy (để AI xử lý).</summary>
    public const double MinCoverage = 0.7;

    /// <summary>
    /// Tìm các vùng trong bài nộp trùng với template. Template được ghép theo từng đoạn: mỗi đoạn là các token
    /// khớp liên tiếp (trùng cả Type và Text, không xét vị trí) và các đoạn phải theo đúng thứ tự của template.
    /// Nhờ vậy template có thân hàm rỗng (vd "{ }") vẫn khớp khi sinh viên viết code vào giữa.
    /// Trả về tọa độ chính xác (dòng/cột) của từng đoạn để che, sắp theo thứ tự xuất hiện.
    /// Trả về rỗng nếu các đoạn khớp chưa đủ <see cref="MinCoverage"/> của template.
    /// </summary>
    public static List<TemplateRegion> FindTemplateRegions(IReadOnlyList<Token> template, IReadOnlyList<Token> submission)
    {
        var regions = new List<TemplateRegion>();
        if (template.Count == 0)
        {
            return regions;
        }

        var chunks = new List<(int T, int S, int Len)>();
        FindChunks(template, submission, 0, template.Count, 0, submission.Count,
            Math.Min(MinChunkTokens, template.Count), chunks);

        if (chunks.Sum(c => c.Len) < template.Count * MinCoverage)
        {
            return regions;
        }

        foreach (var (_, s, len) in chunks.OrderBy(c => c.S))
        {
            var first = submission[s];
            var last = submission[s + len - 1];
            regions.Add(new TemplateRegion(
                s, s + len - 1,
                first.Line, first.Column,
                last.EndLine, last.EndColumn));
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

    // Lấy đoạn khớp dài nhất trong [tFrom,tTo) x [sFrom,sTo), rồi tìm tiếp bên trái và bên phải nó
    // (giữ đúng thứ tự template). Dừng khi đoạn dài nhất ngắn hơn minLen.
    private static void FindChunks(IReadOnlyList<Token> t, IReadOnlyList<Token> s,
        int tFrom, int tTo, int sFrom, int sTo, int minLen, List<(int T, int S, int Len)> output)
    {
        if (tFrom >= tTo || sFrom >= sTo)
        {
            return;
        }

        var best = (T: -1, S: -1, Len: 0);
        var prev = new int[sTo - sFrom + 1];
        var curr = new int[sTo - sFrom + 1];
        for (var i = tFrom; i < tTo; i++)
        {
            for (var j = sFrom; j < sTo; j++)
            {
                var jj = j - sFrom + 1;
                if (t[i].Type == s[j].Type && t[i].Text == s[j].Text)
                {
                    curr[jj] = prev[jj - 1] + 1;
                    if (curr[jj] > best.Len)
                    {
                        best = (i - curr[jj] + 1, j - curr[jj] + 1, curr[jj]);
                    }
                }
                else
                {
                    curr[jj] = 0;
                }
            }
            (prev, curr) = (curr, prev);
            Array.Clear(curr);
        }

        if (best.Len < minLen)
        {
            return;
        }

        output.Add(best);
        FindChunks(t, s, tFrom, best.T, sFrom, best.S, minLen, output);
        FindChunks(t, s, best.T + best.Len, tTo, best.S + best.Len, sTo, minLen, output);
    }
}
