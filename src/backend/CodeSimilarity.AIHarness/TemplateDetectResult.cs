using System.Text.Json.Serialization;

namespace CodeSimilarity.AIHarness;

/// <summary>Kết quả AI tìm template trong 1 bài nộp.</summary>
public class TemplateDetectResult
{
    [JsonPropertyName("has_template")] public bool HasTemplate { get; set; }

    [JsonPropertyName("regions")] public List<TemplateLineRegion> Regions { get; set; } = [];
}

/// <summary>Vùng template theo dòng của bài nộp (bắt đầu từ 1, gồm cả hai đầu).</summary>
public class TemplateLineRegion
{
    [JsonPropertyName("start_line")] public int StartLine { get; set; }

    [JsonPropertyName("end_line")] public int EndLine { get; set; }

    [JsonPropertyName("reason")] public string Reason { get; set; } = "";
}
