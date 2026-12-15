using CodeSimilarity.Matching;

namespace CodeSimilarity.Api.Services;

/// <summary>Cấu hình chọn cặp gửi AI. Bind từ section "AiPairCheck" trong appsettings.</summary>
public class PairSelectionOptions
{
    /// <summary>Vùng xám: chỉ cặp có điểm Lớp 1 từ mức này đến dưới MaxSimilarity mới gửi AI.</summary>
    public double MinSimilarity { get; set; } = 50;

    /// <summary>Từ mức này trở lên thuật toán đã đủ chắc, không cần AI.</summary>
    public double MaxSimilarity { get; set; } = 85;

    /// <summary>Tối đa bao nhiêu cặp gửi AI mỗi lượt quét (lấy cặp điểm cao nhất), để giới hạn chi phí.</summary>
    public int MaxPairs { get; set; } = 30;
}

/// <summary>Chọn các cặp "căng" cần AI xem lại. Cặp giống hệt nhau (cùng nhóm trùng 100%) đã chắc chắn nên không cần gửi.</summary>
public static class PairSelector
{
    public static List<PairOutcome> Select(IEnumerable<PairOutcome> pairs, IReadOnlyList<IdenticalGroup> identicalGroups,
        PairSelectionOptions options)
    {
        bool InSameGroup(PairOutcome p) => identicalGroups.Any(g =>
            g.SubmissionIds.Contains(p.NameA) && g.SubmissionIds.Contains(p.NameB));

        return pairs
            .Where(p => p.Result.Jaccard * 100 >= options.MinSimilarity && p.Result.Jaccard * 100 < options.MaxSimilarity && !InSameGroup(p))
            .OrderByDescending(p => p.Result.Jaccard)
            .Take(options.MaxPairs)
            .ToList();
    }
}
