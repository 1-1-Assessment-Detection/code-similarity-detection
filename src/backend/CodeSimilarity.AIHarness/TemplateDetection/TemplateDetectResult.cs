using System.Text.Json.Serialization;
using CodeSimilarity.CodeTokenizer;

namespace CodeSimilarity.AIHarness;

/// <summary>Phản hồi JSON thô của AI: status + danh sách ID ứng viên.</summary>
public class AiTemplateResponse
{
    [JsonPropertyName("status")] public string Status { get; set; } = "";

    [JsonPropertyName("candidateIds")] public List<string> CandidateIds { get; set; } = [];
}

/// <summary>Kết quả sau khi hệ thống đã xác minh ID AI trả về và tra tọa độ từ Tree-sitter.</summary>
public class TemplateDetectResult
{
    /// <summary>Status AI trả về (nguyên văn).</summary>
    public string Status { get; set; } = "";

    /// <summary>ID AI trả về (nguyên văn, chưa lọc).</summary>
    public List<string> RawIds { get; set; } = [];

    /// <summary>Các ứng viên hợp lệ, kèm tọa độ từ Tree-sitter, theo thứ tự xuất hiện trong file.</summary>
    public List<Candidate> Candidates { get; set; } = [];

    /// <summary>ID AI trả về nhưng không có trong danh sách ứng viên (AI bịa hoặc bị tiêm lệnh) nên bị loại.</summary>
    public List<string> RejectedIds { get; set; } = [];

    /// <summary>ID có thật nhưng nội dung không khớp câu lệnh nào còn lại của code mẫu (AI chọn nhầm hoặc bị lừa) nên không che.</summary>
    public List<string> NotInTemplateIds { get; set; } = [];

    /// <summary>Các vùng cần che: ứng viên liền kề nhau được gộp thành một vùng.</summary>
    public List<CoveredRegion> Regions { get; set; } = [];

    public bool HasTemplate => Regions.Count > 0;
}

/// <summary>Một vùng cần che. Dòng từ 1, cột từ 0; điểm kết thúc nằm ngay sau ký tự cuối.</summary>
public record CoveredRegion(
    IReadOnlyList<string> CandidateIds,
    int StartLine, int StartColumn,
    int EndLine, int EndColumn);
