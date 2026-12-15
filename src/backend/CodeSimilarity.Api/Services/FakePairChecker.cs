using CodeSimilarity.AIHarness;

namespace CodeSimilarity.Api.Services;

/// <summary>
/// Bản giả để dựng và thử luồng phía API khi module AI thật chưa xong: quy đổi mức nghi vấn từ điểm Lớp 1,
/// không gọi AI. Khi có bản thật thì đăng ký bản thật thay cho lớp này trong Program.cs.
/// </summary>
public class FakePairChecker : IPairChecker
{
    public Task<PairCheckResult> CheckAsync(PairCheckRequest r, CancellationToken cancellationToken = default)
    {
        var risk = r.Similarity >= 85 ? "high" : r.Similarity >= 70 ? "medium" : "low";
        return Task.FromResult(new PairCheckResult(true, risk, r.SegmentsA, r.SegmentsB,
            $"[Giả lập] Điểm tương đồng Lớp 1 là {r.Similarity:F1}%, chưa có AI đánh giá.", "fake", 0));
    }
}
