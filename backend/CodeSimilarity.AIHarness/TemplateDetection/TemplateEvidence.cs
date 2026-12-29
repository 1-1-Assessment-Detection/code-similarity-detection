using CodeSimilarity.CodeTokenizer;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;

namespace CodeSimilarity.AIHarness;

/// <summary>
/// Kiểm tra bằng code thường, không tin lời AI: ứng viên AI chọn phải khớp một câu lệnh của code mẫu.
/// So theo loại token (tên biến/hàm đều là "ID") nên đổi tên, thêm kiểu hay giá trị mặc định vẫn khớp.
/// Mỗi câu lệnh code mẫu chỉ xác nhận được một ứng viên, nên phần bị che không bao giờ lớn hơn code mẫu.
/// </summary>
internal sealed class TemplateEvidence
{
    // Độ giống tối thiểu (Dice trên dãy con chung dài nhất) giữa ứng viên và câu lệnh code mẫu
    private const double MinSimilarity = 0.6;

    private readonly List<string[]> _templateStatements;
    private readonly bool[] _used;
    private readonly List<Token> _submissionTokens;

    public TemplateEvidence(string template, string submission, string language)
    {
        var templateTokens = Tokenizer.Tokenize(template, language);
        _templateStatements = CandidateExtractor.Extract(template, language)
            .Select(c => TypesIn(templateTokens, c))
            .Where(types => types.Length > 0)
            .ToList();
        _used = new bool[_templateStatements.Count];
        _submissionTokens = Tokenizer.Tokenize(submission, language);
    }

    /// <summary>true nếu ứng viên khớp một câu lệnh code mẫu chưa dùng; câu lệnh đó được đánh dấu đã dùng.</summary>
    public bool Claim(Candidate candidate)
    {
        var types = TypesIn(_submissionTokens, candidate);
        if (types.Length == 0) return false;

        var best = -1;
        var bestScore = MinSimilarity;
        for (var i = 0; i < _templateStatements.Count; i++)
        {
            // Phải cùng loại câu lệnh (cùng token đầu: class với class, def với def, return với return)
            if (_used[i] || _templateStatements[i][0] != types[0]) continue;
            var score = Dice(types, _templateStatements[i]);
            if (score >= bestScore)
            {
                (best, bestScore) = (i, score);
                if (score == 1) break;
            }
        }
        if (best < 0) return false;
        _used[best] = true;
        return true;
    }

    private static string[] TypesIn(List<Token> tokens, Candidate c) =>
        tokens.Where(t => (t.Line, t.Column).CompareTo((c.Line, c.Column)) >= 0
                          && (t.EndLine, t.EndColumn).CompareTo((c.EndLine, c.EndColumn)) <= 0)
            .Select(t => t.Type).ToArray();

    // 2 * độ dài dãy con chung dài nhất / tổng độ dài hai dãy
    private static double Dice(string[] a, string[] b)
    {
        var row = new int[b.Length + 1];
        foreach (var x in a)
        {
            var diagonal = 0;
            for (var j = 1; j <= b.Length; j++)
            {
                var above = row[j];
                row[j] = x == b[j - 1] ? diagonal + 1 : Math.Max(row[j], row[j - 1]);
                diagonal = above;
            }
        }
        return 2.0 * row[b.Length] / (a.Length + b.Length);
    }
}
