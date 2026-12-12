using System.Text.Json.Serialization;

namespace CodeSimilarity.AIHarness;

/// <summary>Kết quả AI tìm template trong 1 bài nộp (đã được đối chiếu lại với file gốc).</summary>
public class TemplateDetectResult
{
    [JsonPropertyName("has_template")] public bool HasTemplate { get; set; }

    /// <summary>Các vùng đã đối chiếu khớp với nội dung file (số dòng đã được sửa nếu AI báo lệch).</summary>
    [JsonPropertyName("regions")] public List<TemplateLineRegion> Regions { get; set; } = [];

    /// <summary>Các vùng AI báo nhưng không đối chiếu được với file nên bị loại.</summary>
    [JsonIgnore] public List<TemplateLineRegion> RejectedRegions { get; set; } = [];
}

/// <summary>Vùng template theo dòng của bài nộp (bắt đầu từ 1, gồm cả hai đầu).</summary>
public class TemplateLineRegion
{
    [JsonPropertyName("start_line")] public int StartLine { get; set; }

    [JsonPropertyName("end_line")] public int EndLine { get; set; }

    [JsonPropertyName("start_text")] public string StartText { get; set; } = "";

    [JsonPropertyName("end_text")] public string EndText { get; set; } = "";

    [JsonPropertyName("reason")] public string Reason { get; set; } = "";

    /// <summary>true nếu số dòng AI báo bị lệch và đã được sửa lại theo nội dung file.</summary>
    [JsonIgnore] public bool Corrected { get; set; }
}
