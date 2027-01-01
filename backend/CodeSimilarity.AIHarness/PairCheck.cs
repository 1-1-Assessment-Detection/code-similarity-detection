using CodeSimilarity.AIHarness.Models;

namespace CodeSimilarity.AIHarness;

// Hợp đồng giữa API (gọi) và module AI (thực thi) cho bước kiểm tra một cặp bài "căng".
// API chỉ gọi IPairChecker: CheckAllAsync cho cả danh sách, CheckAsync cho một cặp. Code chấm thật nằm ở AiPairChecker.
// Module AI chỉ cần cài IPairChecker; phần chọn cặp, lưu DB, hiển thị do API lo.

/// <summary>Khoảng dòng, dòng bắt đầu từ 1.</summary>
public record LineRange(int FromLine, int ToLine);

/// <param name="CodeA">Code bài A đã bỏ template và comment (giữ nguyên số dòng gốc).</param>
/// <param name="Similarity">Điểm Lớp 1 (0-100).</param>
/// <param name="SegmentsA">Các đoạn nghi trùng của bài A do Lớp 1 tìm ra.</param>
/// <param name="TemplateCode">Code khung của giảng viên, null nếu không có.</param>
/// <param name="Language">"cpp" hoặc "python".</param>
/// <param name="ClassSubmissions">Code gốc cả lớp trong lượt quét (chưa bỏ template/comment), để AI đếm một đoạn code có ở bao nhiêu bài; null thì AI không đếm được.</param>
public record PairCheckRequest(
    string NameA, string NameB,
    string CodeA, string CodeB,
    double Similarity,
    IReadOnlyList<LineRange> SegmentsA, IReadOnlyList<LineRange> SegmentsB,
    string? TemplateCode, string Language,
    IReadOnlyList<SessionSubmission>? ClassSubmissions = null);

/// <param name="Success">false nếu AI lỗi/trả sai quá số lần thử; khi đó API dùng kết quả Lớp 1.</param>
/// <param name="RiskLevel">"low" | "medium" | "high".</param>
/// <param name="Explanation">Tiếng Việt.</param>
/// <param name="Attempts">Số lần đã gọi AI (tối đa 3).</param>
/// <param name="AttemptLogs">Log từng lần gọi AI, mỗi phần tử ứng với một dòng bảng ai_attempts; null nếu không gọi AI thật.</param>
/// <param name="SimilarityPercent">Phần trăm chép (0-100) do AI tự chấm, không dựa vào điểm Lớp 1; null nếu prompt không hỏi (trước v5).</param>
public record PairCheckResult(
    bool Success, string RiskLevel,
    IReadOnlyList<LineRange> MatchedLinesA, IReadOnlyList<LineRange> MatchedLinesB,
    string Explanation, string PromptVersion, int Attempts, string? Error = null,
    IReadOnlyList<AiAttemptLog>? AttemptLogs = null,
    int? SimilarityPercent = null);

public interface IPairChecker
{
    /// <summary>Chấm một cặp bài, trả về kết quả chấm hoặc lỗi.</summary>
    Task<PairCheckResult> CheckAsync(PairCheckRequest request, CancellationToken cancellationToken = default);

    /// <summary>Số cặp được chấm cùng lúc khi gọi <see cref="CheckAllAsync"/>.</summary>
    int Workers => AiPairWorkers.DefaultWorkers;

    /// <summary>Chấm cả danh sách, nhiều cặp cùng lúc; cặp nào xong trước trả về trước (xem <see cref="AiPairWorkers"/>).</summary>
    IAsyncEnumerable<AiPairOutcome> CheckAllAsync(IReadOnlyList<PairCheckRequest> requests, CancellationToken cancellationToken = default) =>
        AiPairWorkers.CheckAllAsync(this, requests, Workers, cancellationToken);
}
