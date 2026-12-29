using CodeSimilarity.Matching;

namespace CodeSimilarity.Api.Services;

/// <summary>Cấu hình chọn cặp gửi AI. Bind từ section "AiPairCheck" trong appsettings.</summary>
public class PairSelectionOptions
{
    /// <summary>Ưu tiên cặp từ mức này đến dưới MaxSimilarity trước khi xét sao chép một phần.</summary>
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
        PairSelectionOptions options, Func<PairOutcome, bool>? isContained = null)
    {
        bool InSameGroup(PairOutcome p) => identicalGroups.Any(g =>
            g.SubmissionIds.Contains(p.NameA) && g.SubmissionIds.Contains(p.NameB));

        if (options.MaxPairs <= 0 || options.MinSimilarity >= options.MaxSimilarity) return [];
        // Xét theo Jaccard giảm dần để cặp bổ sung chỉ dùng chỗ còn trống.
        return pairs
            .Where(p => p.Result.Jaccard * 100 < options.MaxSimilarity)
            .OrderByDescending(p => p.Result.Jaccard)
            .Where(p => !InSameGroup(p) && (p.Result.Jaccard * 100 >= options.MinSimilarity ||
                (p.Result.Jaccard < .50 && isContained?.Invoke(p) == true)))
            .Take(options.MaxPairs)
            .ToList();
    }
}
