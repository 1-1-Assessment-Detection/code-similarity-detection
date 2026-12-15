using System.Text.Json;

namespace CodeSimilarity.AIHarness;

// BẢN TẠM để harness chạy được trước. Nguyên thay bằng bản đầy đủ (kèm test) ở issue #46:
// giữ nguyên tên lớp, namespace và chữ ký Validate để AiPairChecker không phải sửa.

/// <summary>Kiểm tra câu trả lời JSON của AI Lớp 2 trước khi dùng.</summary>
public static class SelfCheck
{
    private static readonly string[] Fields = ["risk_level", "matched_lines", "ai_explanation"];
    private static readonly string[] RiskLevels = ["low", "medium", "high"];

    /// <summary>Trả danh sách lỗi (tiếng Việt, đủ rõ để gửi lại cho AI); rỗng = hợp lệ.</summary>
    /// <param name="lineCountA">Số dòng bài A: matched_lines là dòng của bài A.</param>
    /// <param name="lineCountB">Chưa dùng: giữ lại vì có thể phải kiểm cả bài B sau buổi hỏi mentor.</param>
    public static IReadOnlyList<string> Validate(string aiJson, int lineCountA, int lineCountB)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(aiJson); }
        catch (JsonException) { return ["Câu trả lời không phải JSON hợp lệ."]; }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return ["Câu trả lời phải là một đối tượng JSON."];

            var errors = new List<string>();
            var names = root.EnumerateObject().Select(p => p.Name).ToList();
            foreach (var missing in Fields.Except(names)) errors.Add($"Thiếu trường \"{missing}\".");
            foreach (var extra in names.Except(Fields)) errors.Add($"Thừa trường \"{extra}\", chỉ được có 3 trường.");

            if (root.TryGetProperty("risk_level", out var risk)
                && (risk.ValueKind != JsonValueKind.String || !RiskLevels.Contains(risk.GetString())))
                errors.Add("\"risk_level\" phải là \"low\", \"medium\" hoặc \"high\".");

            if (root.TryGetProperty("matched_lines", out var lines))
            {
                if (lines.ValueKind != JsonValueKind.Array) errors.Add("\"matched_lines\" phải là danh sách.");
                else
                {
                    var i = 0;
                    foreach (var item in lines.EnumerateArray())
                    {
                        i++;
                        if (item.ValueKind != JsonValueKind.Object
                            || item.EnumerateObject().Count() != 2
                            || !item.TryGetProperty("from_line", out var from) || !from.TryGetInt32(out var f)
                            || !item.TryGetProperty("to_line", out var to) || !to.TryGetInt32(out var t))
                        {
                            errors.Add($"matched_lines[{i}] phải có đúng 2 số nguyên \"from_line\" và \"to_line\".");
                            continue;
                        }
                        if (f < 1 || f > t || t > lineCountA)
                            errors.Add($"matched_lines[{i}] = {f}..{t} sai: phải có 1 <= from_line <= to_line <= {lineCountA} (số dòng bài A).");
                    }
                }
            }

            if (root.TryGetProperty("ai_explanation", out var explanation)
                && (explanation.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(explanation.GetString())))
                errors.Add("\"ai_explanation\" phải là chuỗi tiếng Việt, không rỗng.");

            return errors;
        }
    }
}
