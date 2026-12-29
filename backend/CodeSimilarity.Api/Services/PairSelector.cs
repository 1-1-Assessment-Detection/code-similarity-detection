using CodeSimilarity.CodeTokenizer;
using CodeSimilarity.Matching;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;

namespace CodeSimilarity.Api.Services;

/// <summary>Cấu hình chọn cặp gửi AI từ section AiPairCheck. Các ngưỡng Similarity dùng thang 0–100.</summary>
public class PairSelectionOptions
{
    public double MinSimilarity { get; set; } = 50;
    public double MaxSimilarity { get; set; } = 85;
    public int MaxPairs { get; set; } = 30;
    public int MaxTier1Pairs { get; set; } = 20;
    public int MaxTier2Pairs { get; set; } = 10;

    public double StructuralMinSimilarity { get; set; } = 12;
    public int MinTokenCount { get; set; } = 25;
    public double MinTokenLengthRatio { get; set; } = .50;
    public double MinContainment { get; set; } = .25;
    public int MinUnusedVariables { get; set; } = 2;
    public double IdentifierSimilarityThreshold { get; set; } = .60;
    public double K6Containment { get; set; } = .65;
}

public static class PairSelector
{
    public static List<PairOutcome> Select(IEnumerable<PairOutcome> pairs, IReadOnlyList<IdenticalGroup> identicalGroups,
        PairSelectionOptions options, Func<PairOutcome, bool>? isContained = null,
        IReadOnlyDictionary<string, IReadOnlyList<Token>>? tokens = null,
        IReadOnlyDictionary<string, string>? cleanedCode = null, CancellationToken ct = default)
    {
        if (options.MaxPairs <= 0 || options.MinSimilarity >= options.MaxSimilarity) return [];

        var groups = identicalGroups.SelectMany(g => g.SubmissionIds.Select(id => (id, g)))
            .ToDictionary(x => x.id, x => x.g);
        bool Eligible(PairOutcome p) => p.NameA != p.NameB && p.Result.Jaccard * 100 < options.MaxSimilarity &&
            (!groups.TryGetValue(p.NameA, out var group) || groups.GetValueOrDefault(p.NameB) != group);

        // AI Harness đặt MinSimilarity = 0 để lấy toàn bộ cặp, kể cả khi không có tầng 2.
        bool twoTiers = options.MinSimilarity > 0 && (tokens != null || isContained != null);
        int first = twoTiers ? Math.Min(options.MaxPairs, options.MaxTier1Pairs) : options.MaxPairs;
        var pool = pairs.Where(Eligible).DistinctBy(p => string.CompareOrdinal(p.NameA, p.NameB) < 0
            ? (p.NameA, p.NameB) : (p.NameB, p.NameA)).ToList();
        var selected = pool.Where(p => p.Result.Jaccard * 100 >= options.MinSimilarity)
            .OrderByDescending(p => p.Result.Jaccard).Take(first).ToList();
        int limit = Math.Min(options.MaxTier2Pairs, options.MaxPairs - selected.Count);
        if (!twoTiers || limit <= 0) return selected;

        var low = pool.Where(p => p.Result.Jaccard * 100 < options.MinSimilarity)
            .OrderByDescending(Score).ThenBy(p => p.NameA, StringComparer.Ordinal)
            .ThenBy(p => p.NameB, StringComparer.Ordinal).ToList();
        if (low.Count == 0) return selected;

        var priority = tokens == null ? [] : FindSources(low, tokens, cleanedCode, options, ct);
        foreach (var pair in low.Where(priority.Contains))
        {
            selected.Add(pair);
            if (--limit == 0) return selected;
        }

        // Chỉ tính K6 cho cặp chưa chọn khi tầng 2 còn chỗ, kể cả dưới ngưỡng L4.
        if (isContained != null)
            selected.AddRange(low.Where(p => !priority.Contains(p) && isContained(p)).Take(limit));
        return selected;
    }

    private static double Score(PairOutcome p) =>
        .6 * Math.Max(p.Result.ContainmentA, p.Result.ContainmentB) + .4 * p.Result.Jaccard;

    private static HashSet<PairOutcome> FindSources(List<PairOutcome> low,
        IReadOnlyDictionary<string, IReadOnlyList<Token>> tokens, IReadOnlyDictionary<string, string>? code,
        PairSelectionOptions options, CancellationToken ct)
    {
        var ids = new Dictionary<string, HashSet<string>>();
        var flagged = new HashSet<string>();
        foreach (var (name, file) in tokens)
        {
            ct.ThrowIfCancellationRequested();
            if (file.Count < options.MinTokenCount) continue;
            ids[name] = file.Where(t => t.Type == Tokenizer.IdentifierType).Select(t => t.Text).ToHashSet();
            if (CountUnused(file) >= options.MinUnusedVariables) flagged.Add(name);
        }

        // Các biến thể dùng chung tên biến dễ lấn át bài nguồn đã đổi tên.
        var siblings = new HashSet<string>();
        foreach (var (name, names) in ids)
        {
            ct.ThrowIfCancellationRequested();
            foreach (var suspect in flagged)
            {
                var other = ids[suspect];
                int shared = names.Count(other.Contains);
                int union = names.Count + other.Count - shared;
                if (union > 0 && (double)shared / union >= options.IdentifierSimilarityThreshold)
                {
                    siblings.Add(name);
                    break;
                }
            }
        }

        var best = new Dictionary<string, string>();
        var result = new HashSet<PairOutcome>();
        foreach (var p in low)
        {
            if (p.Result.Jaccard * 100 < options.StructuralMinSimilarity ||
                !ids.ContainsKey(p.NameA) || !ids.ContainsKey(p.NameB)) continue;
            var (variant, source) = flagged.Contains(p.NameA) ? (p.NameA, p.NameB) : (p.NameB, p.NameA);
            if (!flagged.Contains(variant) || flagged.Contains(source) || siblings.Contains(source)) continue;
            int a = tokens[variant].Count, b = tokens[source].Count;
            if (Math.Min(a, b) < options.MinTokenLengthRatio * Math.Max(a, b) &&
                Math.Max(p.Result.ContainmentA, p.Result.ContainmentB) < options.MinContainment) continue;

            // Danh sách đã giảm dần theo điểm. Giữ các bản nguồn giống hệt nhau cho từng cặp sinh viên.
            if (best.TryAdd(variant, source) ||
                (code != null && code[source] == code[best[variant]])) result.Add(p);
        }
        return result;
    }

    // Tín hiệu ở cấp dòng, không suy luận luồng dữ liệu hoặc thay đổi token tính điểm.
    private static int CountUnused(IReadOnlyList<Token> tokens)
    {
        var assignments = new Dictionary<string, int>();
        var used = new HashSet<string>();
        foreach (var line in tokens.GroupBy(t => t.Line))
        {
            var row = line.ToArray();
            int i = row[0].Type == "primitive_type" ? 1 : 0;
            if (row.Length >= i + 3 && row[i].Type == Tokenizer.IdentifierType && row[i + 1].Type == "=" &&
                row.Skip(i + 2).All(t => t.Text == row[i].Text ||
                    t.Type is "integer" or "number_literal" or "float" or "+" or "-" or "*" or "/" or "%" or "(" or ")" or ";"))
            {
                string name = row[i].Text;
                assignments[name] = assignments.GetValueOrDefault(name) + 1;
                continue;
            }
            foreach (var token in row)
                if (token.Type == Tokenizer.IdentifierType) used.Add(token.Text);
        }
        return assignments.Count(x => x.Value >= 2 && !used.Contains(x.Key));
    }
}
