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

    /// <summary>Giữ hạn ngạch mỗi tầng ở lượt đầu, chỉ bù tới MaxPairs sau lượt đó.</summary>
    public bool UseSpareSlots { get; set; } = true;
    public double FallbackMinSimilarity { get; set; } = 10;
    public double FallbackK6Containment { get; set; } = .60;
}

public static class PairSelector
{
    public static List<PairOutcome> Select(IEnumerable<PairOutcome> pairs, IReadOnlyList<IdenticalGroup> identicalGroups,
        PairSelectionOptions options, Func<PairOutcome, bool>? isContained = null,
        IReadOnlyDictionary<string, IReadOnlyList<Token>>? tokens = null,
        IReadOnlyDictionary<string, string>? cleanedCode = null, CancellationToken ct = default) =>
        SelectWithContainment(pairs, identicalGroups, options,
            isContained == null ? null : p => isContained(p) ? 1d : null, _ => true, tokens, cleanedCode, ct);

    public static List<PairOutcome> SelectWithContainment(IEnumerable<PairOutcome> pairs, IReadOnlyList<IdenticalGroup> identicalGroups,
        PairSelectionOptions options, Func<PairOutcome, double?>? containment, Func<PairOutcome, bool> hasCoverage,
        IReadOnlyDictionary<string, IReadOnlyList<Token>>? tokens = null,
        IReadOnlyDictionary<string, string>? cleanedCode = null, CancellationToken ct = default)
    {
        if (options.MaxPairs <= 0 || options.MinSimilarity >= options.MaxSimilarity) return [];

        var groups = identicalGroups.SelectMany(g => g.SubmissionIds.Select(id => (id, g)))
            .ToDictionary(x => x.id, x => x.g);
        bool Eligible(PairOutcome p) => p.NameA != p.NameB && p.Result.Jaccard * 100 < options.MaxSimilarity &&
            (!groups.TryGetValue(p.NameA, out var group) || groups.GetValueOrDefault(p.NameB) != group);

        // AI Harness đặt MinSimilarity = 0 để lấy toàn bộ cặp, kể cả khi không có tầng 2.
        bool twoTiers = options.MinSimilarity > 0 && (tokens != null || containment != null);
        int first = twoTiers ? Math.Min(options.MaxPairs, options.MaxTier1Pairs) : options.MaxPairs;
        var pool = pairs.Where(Eligible).DistinctBy(p => string.CompareOrdinal(p.NameA, p.NameB) < 0
            ? (p.NameA, p.NameB) : (p.NameB, p.NameA)).ToList();
        var gray = pool.Where(p => p.Result.Jaccard * 100 >= options.MinSimilarity)
            .OrderByDescending(p => p.Result.Jaccard).Take(options.MaxPairs).ToList();
        var selected = gray.Take(first).ToList();
        if (!twoTiers || selected.Count == options.MaxPairs) return selected;

        // P1: bảo toàn hai hạn ngạch trước, sau đó ưu tiên phần vùng xám còn dư.
        int remaining = options.MaxPairs - selected.Count;
        int reserved = Math.Clamp(options.MaxTier2Pairs, 0, remaining);
        int extraGray = options.UseSpareSlots && first > 0 ? gray.Count - selected.Count : 0;
        int limit = options.UseSpareSlots && reserved > 0 ? Math.Max(reserved, remaining - extraGray) : reserved;
        if (limit == 0)
        {
            selected.AddRange(gray.Skip(first).Take(Math.Min(extraGray, remaining)));
            return selected;
        }

        var low = pool.Where(p => p.Result.Jaccard * 100 < options.MinSimilarity)
            .OrderByDescending(Score).ThenBy(p => p.NameA, StringComparer.Ordinal)
            .ThenBy(p => p.NameB, StringComparer.Ordinal).ToList();
        var sources = new Sources();
        if (tokens != null && low.Count > 0)
            FindSources(low, tokens, cleanedCode, options, sources, ct);

        var second = low.Where(sources.Primary.Contains).Take(limit).ToList();
        // Chỉ dò đoạn trùng của nhóm K6 sát ngưỡng khi P1 còn dư suất.
        var nearK6 = new HashSet<PairOutcome>();
        if (containment != null && second.Count < limit)
        {
            foreach (var pair in low)
            {
                if (sources.Primary.Contains(pair) || containment(pair) is not double ratio) continue;
                if (ratio >= options.K6Containment)
                {
                    if (!hasCoverage(pair)) continue;
                    second.Add(pair);
                    if (second.Count == limit) break;
                }
                else if (options.UseSpareSlots && ratio >= options.FallbackK6Containment)
                    nearK6.Add(pair);
            }
        }

        selected.AddRange(second.Take(reserved));
        selected.AddRange(gray.Skip(first).Take(Math.Min(extraGray, options.MaxPairs - selected.Count)));
        selected.AddRange(second.Skip(reserved));
        if (!options.UseSpareSlots || selected.Count == options.MaxPairs) return selected;

        sources.Fallback.ExceptWith(second);
        selected.AddRange(low.Where(p => sources.Fallback.Contains(p) || (nearK6.Contains(p) && hasCoverage(p)))
            .Take(options.MaxPairs - selected.Count));
        if (selected.Count < options.MaxPairs && sources.Alternatives.Count > 0)
            AddUnseen(selected, sources.Alternatives, options.MaxPairs, ct);
        if (selected.Count < options.MaxPairs && sources.Reserve.Count > 0)
            selected.AddRange(sources.Reserve.Except(selected).Take(options.MaxPairs - selected.Count));
        return selected;
    }

    // P3: chỉ xét nguồn khác đã qua điều kiện L4. Cập nhật độ phủ sau mỗi lần chọn.
    private static void AddUnseen(List<PairOutcome> selected, List<PairOutcome> alternatives, int cap, CancellationToken ct)
    {
        var seen = selected.SelectMany(p => new[] { p.NameA, p.NameB }).ToHashSet();
        foreach (int required in new[] { 2, 1 })
        foreach (var p in alternatives)
        {
            ct.ThrowIfCancellationRequested();
            if ((seen.Contains(p.NameA) ? 0 : 1) + (seen.Contains(p.NameB) ? 0 : 1) != required) continue;
            selected.Add(p);
            seen.Add(p.NameA);
            seen.Add(p.NameB);
            if (selected.Count == cap) return;
        }
    }

    private static double Score(PairOutcome p) =>
        .6 * Math.Max(p.Result.ContainmentA, p.Result.ContainmentB) + .4 * p.Result.Jaccard;

    private sealed class Sources
    {
        public HashSet<PairOutcome> Primary { get; } = [];
        public HashSet<PairOutcome> Fallback { get; } = [];
        public List<PairOutcome> Alternatives { get; } = [];
        public List<PairOutcome> Reserve { get; } = [];
    }

    private static void FindSources(List<PairOutcome> low,
        IReadOnlyDictionary<string, IReadOnlyList<Token>> tokens, IReadOnlyDictionary<string, string>? code,
        PairSelectionOptions options, Sources sources, CancellationToken ct)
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
        if (flagged.Count == 0) return;

        bool SimilarNames(string left, string right)
        {
            var names = ids[left];
            var other = ids[right];
            int shared = names.Count(other.Contains);
            int union = names.Count + other.Count - shared;
            return union > 0 && (double)shared / union >= options.IdentifierSimilarityThreshold;
        }

        // Các biến thể dùng chung tên biến dễ lấn át bài nguồn đã đổi tên.
        var siblings = new HashSet<string>();
        foreach (var name in ids.Keys)
        {
            ct.ThrowIfCancellationRequested();
            if (!flagged.Contains(name) && flagged.Any(suspect => SimilarNames(name, suspect)))
                siblings.Add(name);
        }

        var best = new Dictionary<string, string>();
        var near = new Dictionary<string, string>();
        var reserve = new Dictionary<string, PairOutcome>();
        foreach (var p in low)
        {
            bool primary = p.Result.Jaccard * 100 >= options.StructuralMinSimilarity;
            if (!primary && (!options.UseSpareSlots || p.Result.Jaccard * 100 < options.FallbackMinSimilarity)) continue;
            if (!ids.ContainsKey(p.NameA) || !ids.ContainsKey(p.NameB)) continue;
            var (variant, source) = flagged.Contains(p.NameA) ? (p.NameA, p.NameB) : (p.NameB, p.NameA);
            if (!flagged.Contains(variant) || flagged.Contains(source)) continue;
            int a = tokens[variant].Count, b = tokens[source].Count;
            if (Math.Min(a, b) < options.MinTokenLengthRatio * Math.Max(a, b) &&
                Math.Max(p.Result.ContainmentA, p.Result.ContainmentB) < options.MinContainment) continue;

            // Nếu nguồn chỉ giống tên với bài thứ ba, giữ ứng viên tốt nhất để bù sau cùng.
            if (siblings.Contains(source))
            {
                if (options.UseSpareSlots && !reserve.ContainsKey(variant) && !SimilarNames(variant, source))
                    reserve.Add(variant, p);
                continue;
            }

            // Danh sách đã giảm dần theo điểm. Giữ các bản nguồn giống hệt nhau cho từng cặp sinh viên.
            var matches = primary ? best : near;
            if (matches.TryAdd(variant, source) || (code != null && code[source] == code[matches[variant]]))
                (primary ? sources.Primary : sources.Fallback).Add(p);
            else if (options.UseSpareSlots)
                sources.Alternatives.Add(p);
        }
        foreach (var (variant, pair) in reserve)
            if (!best.ContainsKey(variant) && !near.ContainsKey(variant))
                sources.Reserve.Add(pair);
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
