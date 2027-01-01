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

        ct.ThrowIfCancellationRequested();
        var groups = identicalGroups.SelectMany(g => g.SubmissionIds.Select(id => (id, g)))
            .ToDictionary(x => x.id, x => x.g);
        bool Eligible(PairOutcome p) => p.NameA != p.NameB && p.Result.Jaccard * 100 < options.MaxSimilarity &&
            (!groups.TryGetValue(p.NameA, out var group) || groups.GetValueOrDefault(p.NameB) != group);

        // AI Harness đặt MinSimilarity = 0 để lấy toàn bộ cặp, kể cả khi không có tầng 2.
        bool twoTiers = options.MinSimilarity > 0 && (tokens != null || containment != null);
        int first = twoTiers ? Math.Min(options.MaxPairs, options.MaxTier1Pairs) : options.MaxPairs;
        var all = pairs as IReadOnlyList<PairOutcome> ?? pairs.ToList();
        var pool = all.Where(Eligible).DistinctBy(p => string.CompareOrdinal(p.NameA, p.NameB) < 0
            ? (p.NameA, p.NameB) : (p.NameB, p.NameA)).ToList();
        var ranked = pool.Where(p => p.Result.Jaccard * 100 >= options.MinSimilarity)
            .OrderByDescending(p => p.Result.Jaccard).ToList();
        if (!twoTiers) return ranked.Take(first).ToList();

        var gray = ranked;
        if (first > 0 && ranked.Count > first)
        {
            // Đếm trước khi cắt danh sách để không tạo ra cơ hội duy nhất giả.
            var counts = ranked.Select(p => p.NameA).Concat(ranked.Select(p => p.NameB)).CountBy(id => id).ToDictionary();
            gray = ranked.OrderByDescending(p => counts[p.NameA] == 1 || counts[p.NameB] == 1).ToList();
        }
        var selected = gray.Take(first).ToList();

        List<PairOutcome> Finish()
        {
            ct.ThrowIfCancellationRequested();
            if (first >= 10 && ranked.Count > first)
                ImproveCoverage(all, ranked, selected, first / 10, options.MaxSimilarity, ct);
            return selected;
        }

        if (selected.Count == options.MaxPairs) return Finish();

        // P1: bảo toàn hai hạn ngạch trước, sau đó ưu tiên phần vùng xám còn dư.
        int remaining = options.MaxPairs - selected.Count;
        int reserved = Math.Clamp(options.MaxTier2Pairs, 0, remaining);
        int extraGray = options.UseSpareSlots && first > 0 ? gray.Count - selected.Count : 0;
        int limit = options.UseSpareSlots && reserved > 0 ? Math.Max(reserved, remaining - extraGray) : reserved;
        if (limit == 0)
        {
            selected.AddRange(gray.Skip(first).Take(Math.Min(extraGray, remaining)));
            return Finish();
        }

        var low = pool.Where(p => p.Result.Jaccard * 100 < options.MinSimilarity)
            .OrderByDescending(Score).ThenBy(p => p.NameA, StringComparer.Ordinal)
            .ThenBy(p => p.NameB, StringComparer.Ordinal).ToList();
        var sources = new Sources();
        if (tokens != null && low.Count > 0)
            FindSources(low, all, tokens, cleanedCode, options, sources, ct);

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
        if (!options.UseSpareSlots || selected.Count == options.MaxPairs) return Finish();

        sources.Fallback.ExceptWith(second);
        selected.AddRange(low.Where(p => sources.Fallback.Contains(p) || (nearK6.Contains(p) && hasCoverage(p)))
            .Take(options.MaxPairs - selected.Count));
        if (selected.Count < options.MaxPairs && sources.Alternatives.Count > 0)
            AddUnseen(selected, sources.Alternatives, options.MaxPairs, ct);
        if (selected.Count < options.MaxPairs && sources.Reserve.Count > 0)
            selected.AddRange(sources.Reserve.Except(selected).Take(options.MaxPairs - selected.Count));
        return Finish();
    }

    // Chỉ đổi cặp có cả hai đầu đã được phủ độc lập bằng điểm cao.
    private static void ImproveCoverage(IReadOnlyList<PairOutcome> all, List<PairOutcome> ranked,
        List<PairOutcome> selected, int limit, double threshold, CancellationToken ct)
    {
        var covered = new HashSet<string>();
        foreach (var pair in all)
        {
            ct.ThrowIfCancellationRequested();
            if (pair.NameA == pair.NameB || pair.Result.Jaccard * 100 < threshold) continue;
            covered.Add(pair.NameA);
            covered.Add(pair.NameB);
        }

        var positions = new Dictionary<PairOutcome, int>();
        for (int i = 0; i < selected.Count; i++)
        {
            var pair = selected[i];
            if (covered.Contains(pair.NameA) && covered.Contains(pair.NameB))
                positions.Add(pair, i);
        }
        if (positions.Count == 0) return;

        var slots = ranked.AsEnumerable().Reverse().Where(positions.ContainsKey)
            .Take(limit).Select(p => positions[p]).ToArray();
        if (slots.Length == 0) return;
        foreach (var pair in selected)
        {
            covered.Add(pair.NameA);
            covered.Add(pair.NameB);
        }
        int next = 0;
        foreach (var pair in ranked)
        {
            ct.ThrowIfCancellationRequested();
            if (covered.Contains(pair.NameA) && covered.Contains(pair.NameB)) continue;
            selected[slots[next++]] = pair;
            covered.Add(pair.NameA);
            covered.Add(pair.NameB);
            if (next == slots.Length) break;
        }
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

    private static void FindSources(List<PairOutcome> low, IReadOnlyList<PairOutcome> all,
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

        var candidates = new List<(PairOutcome Pair, string Variant, string Source)>();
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

            if (primary)
                candidates.Add((p, variant, source));
            else if (near.TryAdd(variant, source) || (code != null && code[source] == code[near[variant]]))
                sources.Fallback.Add(p);
            else
                sources.Alternatives.Add(p);
        }

        var best = ChooseSources(candidates, all, options.MinSimilarity, ct);
        foreach (var (pair, variant, source) in candidates)
        {
            if (source == best[variant] || (code != null && code[source] == code[best[variant]]))
                sources.Primary.Add(pair);
            else if (options.UseSpareSlots)
                sources.Alternatives.Add(pair);
        }
        foreach (var (variant, pair) in reserve)
            if (!best.ContainsKey(variant) && !near.ContainsKey(variant))
                sources.Reserve.Add(pair);
    }

    private static Dictionary<string, string> ChooseSources(
        List<(PairOutcome Pair, string Variant, string Source)> candidates,
        IReadOnlyList<PairOutcome> all, double threshold, CancellationToken ct)
    {
        // Giữ thứ tự điểm gốc khi thiếu bằng chứng hoặc khi hòa.
        var lists = candidates.GroupBy(x => x.Variant)
            .ToDictionary(g => g.Key, g => g.Take(8).Select(x => x.Source).ToArray());
        var best = lists.ToDictionary(x => x.Key, x => x.Value[0]);
        var scores = new Dictionary<(string, string), double>();
        foreach (var list in lists.Values)
        {
            if (list.Length < 3) continue;
            foreach (var a in list)
            foreach (var b in list)
                if (a != b) scores.TryAdd((a, b), 0);
        }
        if (scores.Count == 0) return best;

        // Tận dụng cả điểm >= 85% đã tính, không chạy lại Winnowing.
        foreach (var pair in all)
        {
            ct.ThrowIfCancellationRequested();
            if (scores.ContainsKey((pair.NameA, pair.NameB)))
                scores[(pair.NameA, pair.NameB)] = scores[(pair.NameB, pair.NameA)] = pair.Result.Jaccard;
        }
        foreach (var (variant, list) in lists)
        {
            if (list.Length < 3) continue;
            var ranks = list.Select(a => (Id: a, Min: list.Where(b => b != a)
                .Min(b => scores[(a, b)]))).ToArray();
            if (ranks.All(x => x.Min * 100 >= threshold))
                best[variant] = ranks.MaxBy(x => x.Min).Id;
        }
        return best;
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
