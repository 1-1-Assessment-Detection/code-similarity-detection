// Kiểm tra phản hồi: phân tích JSON và xác thực cấu trúc, kiểu dữ liệu, khoảng dòng bài A.
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace AiV1Experiment;

/// <summary>Phân tích và kiểm tra phản hồi AI theo ba trường của v1 cùng giới hạn tọa độ bài A.</summary>
public static class ResponseValidator
{
    /// <summary>Phân tích JSON từ phản hồi; vẫn thử lấy đối tượng sau lời dẫn nhưng ghi lỗi bọc ngoài JSON.</summary>
    /// <returns>Node đã phân tích nếu có và các mã lỗi; JSON null hợp lệ cũng cho Parsed bằng null.</returns>
    public static (JsonNode? Parsed, List<string> Errors) Parse(string text)
    {
        string stripped = text.Trim();
        if (stripped.Length == 0) return (null, ["empty_response"]);
        // ArgumentException: JsonNode.Parse ném khi khóa trùng; coi là JSON không hợp lệ.
        try { return (JsonNode.Parse(stripped), []); }
        catch (Exception e) when (e is JsonException or ArgumentException) { }
        int brace = stripped.IndexOf('{');
        if (brace >= 0)
        {
            try
            {
                // Ưu tiên dấu { đầu tiên, không lấy nhầm [1] trong lời dẫn.
                var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(stripped[brace..]));
                using var document = JsonDocument.ParseValue(ref reader);
                return (JsonNode.Parse(document.RootElement.GetRawText()), ["markdown_wrapped"]);
            }
            catch (Exception e) when (e is JsonException or ArgumentException) { }
        }
        return (null, stripped.StartsWith("```", StringComparison.Ordinal) || brace > 0
            ? ["markdown_wrapped", "invalid_json"] : ["invalid_json"]);
    }

    /// <summary>Thử đọc số nguyên JSON vào BigInteger, từ chối bool, chuỗi số, số thập phân và ký pháp mũ.</summary>
    /// <param name="node">Giá trị JSON cần kiểm tra theo cú pháp số nguyên.</param>
    /// <param name="value">Số đọc được khi trả true; không sử dụng giá trị này khi trả false.</param>
    /// <returns>True chỉ khi node là số nguyên JSON hợp lệ.</returns>
    public static bool TryInteger(JsonNode? node, out BigInteger value)
    {
        value = default;
        if (node is not JsonValue || node.GetValueKind() != JsonValueKind.Number) return false;
        string raw = node.ToJsonString();
        return Regex.IsMatch(raw, @"\A-?(0|[1-9][0-9]*)\z") && BigInteger.TryParse(raw, out value);
    }

    /// <summary>Trả nội dung khi node là chuỗi JSON, hoặc null nếu thiếu hay sai kiểu.</summary>
    public static string? String(JsonNode? node) => node is JsonValue && node.GetValueKind() == JsonValueKind.String ? node.GetValue<string>() : null;

    /// <summary>Trả danh sách mã lỗi cấu trúc và tọa độ của phản hồi, chuyển lỗi khóa JSON trùng thành invalid_json.</summary>
    /// <param name="text">Nội dung AI trả về, chưa được tin cậy.</param>
    /// <param name="lineCountA">Số dòng bài A theo SourceLines; tọa độ bắt đầu từ 1 và tính cả hai đầu.</param>
    /// <returns>Danh sách rỗng khi hợp lệ; các mã lỗi dùng để lưu kết quả invalid/error.</returns>
    public static List<string> Validate(string text, int lineCountA)
    {
        // Khóa trùng chỉ làm JsonObject ném ArgumentException khi duyệt, nên bắt ở đây.
        try { return ValidateCore(text, lineCountA); }
        catch (ArgumentException) { return ["invalid_json"]; }
    }

    private static List<string> ValidateCore(string text, int lineCountA)
    {
        var (parsed, errors) = Parse(text);
        if (errors.Contains("empty_response") || errors.Contains("invalid_json")) return errors;
        if (parsed is not JsonObject obj) { errors.Add("not_object"); return errors; }
        string[] required = ["risk_level", "matched_lines", "ai_explanation"];
        foreach (var key in required.Except(obj.Select(x => x.Key)).Order(StringComparer.Ordinal)) errors.Add("missing_field:" + key);
        foreach (var key in obj.Select(x => x.Key).Except(required).Order(StringComparer.Ordinal)) errors.Add("extra_field:" + key);
        if (obj.ContainsKey("risk_level") && String(obj["risk_level"]) is not ("low" or "medium" or "high")) errors.Add("invalid_risk_level");
        if (obj.ContainsKey("matched_lines"))
        {
            if (obj["matched_lines"] is not JsonArray ranges) errors.Add("invalid_matched_lines");
            else foreach (var item in ranges)
            {
                if (item is not JsonObject range || range.Count != 2 || !range.ContainsKey("from_line") || !range.ContainsKey("to_line") ||
                    !TryInteger(range["from_line"], out var start) || !TryInteger(range["to_line"], out var end))
                {
                    errors.Add("invalid_matched_lines"); continue;
                }
                if (start < 1 || end < 1 || start > end) errors.Add("line_range_invalid");
                if (end > lineCountA) errors.Add("line_out_of_range");
            }
        }
        if (obj.ContainsKey("ai_explanation") && string.IsNullOrWhiteSpace(String(obj["ai_explanation"]))) errors.Add("invalid_explanation");
        return errors.Distinct(StringComparer.Ordinal).ToList();
    }
}
