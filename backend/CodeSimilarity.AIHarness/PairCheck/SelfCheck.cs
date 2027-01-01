using System.Text;
using System.Text.Json;

namespace CodeSimilarity.AIHarness;

/// <summary>Kiểm tra câu trả lời JSON của AI Lớp 2 trước khi dùng.</summary>
public static class SelfCheck
{
    private static readonly string[] Fields = ["risk_level", "matched_lines", "ai_explanation"];
    private static readonly string[] RiskLevels = ["low", "medium", "high"];
    private static readonly string[] RangeFields = ["from_line", "to_line"];

    /// <summary>Trả danh sách lỗi (tiếng Việt, đủ rõ để gửi lại cho AI); rỗng = hợp lệ.</summary>
    /// <param name="lineCountA">Số dòng bài A: matched_lines luôn là dòng của bài A.</param>
    /// <param name="lineCountB">Số dòng bài B, dùng khi kiểm matched_lines_b.</param>
    /// <param name="requireLinesB">true khi prompt yêu cầu thêm trường matched_lines_b (dòng của bài B, có từ prompt v3).</param>
    /// <param name="requirePercent">true khi prompt yêu cầu thêm trường similarity_percent (có từ prompt v5).</param>
    public static IReadOnlyList<string> Validate(string aiJson, int lineCountA, int lineCountB, bool requireLinesB = false,
        bool requirePercent = false)
    {
        if (string.IsNullOrWhiteSpace(aiJson)) return ["Câu trả lời rỗng."];

        JsonDocument doc;
        try { doc = JsonDocument.Parse(aiJson); }
        catch (JsonException) { return ["Câu trả lời không phải JSON hợp lệ."]; }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return ["Câu trả lời phải là một đối tượng JSON."];

            var errors = new List<string>();
            string[] fields = requireLinesB ? [.. Fields, "matched_lines_b"] : Fields;
            if (requirePercent) fields = [.. fields, "similarity_percent"];
            var names = root.EnumerateObject().Select(p => p.Name).ToList();
            foreach (var missing in fields.Except(names)) errors.Add($"Thiếu trường \"{missing}\".");
            foreach (var extra in names.Distinct().Except(fields)) errors.Add($"Thừa trường \"{extra}\".");

            if (root.TryGetProperty("risk_level", out var risk)
                && (risk.ValueKind != JsonValueKind.String || !RiskLevels.Contains(risk.GetString())))
                errors.Add("\"risk_level\" phải là \"low\", \"medium\" hoặc \"high\".");

            if (requirePercent && root.TryGetProperty("similarity_percent", out var percent))
                CheckPercent(percent, risk, errors);

            if (root.TryGetProperty("matched_lines", out var lines))
                CheckMatchedLines(lines, "matched_lines", lineCountA, "A", errors);

            if (requireLinesB && root.TryGetProperty("matched_lines_b", out var linesB))
                CheckMatchedLines(linesB, "matched_lines_b", lineCountB, "B", errors);

            if (root.TryGetProperty("ai_explanation", out var explanation))
                CheckExplanation(explanation, errors);

            return errors;
        }
    }

    // Số phần trăm phải khớp mức nghi vấn, để giảng viên không gặp cảnh "mức cao" mà chỉ 30%
    private static void CheckPercent(JsonElement percent, JsonElement risk, List<string> errors)
    {
        if (percent.ValueKind != JsonValueKind.Number || !percent.TryGetInt32(out var value) || value is < 0 or > 100)
        {
            errors.Add("\"similarity_percent\" phải là số nguyên từ 0 đến 100.");
            return;
        }

        var expected = value >= 70 ? "high" : value >= 50 ? "medium" : "low";
        // Mức sai định dạng đã có lỗi riêng
        if (risk.ValueKind == JsonValueKind.String && RiskLevels.Contains(risk.GetString()) && risk.GetString() != expected)
            errors.Add($"\"similarity_percent\" = {value} không khớp mức \"{risk.GetString()}\" (low: 0-49, medium: 50-69, high: 70-100). Hãy xem lại bằng chứng rồi sửa cho khớp.");
    }

    private static void CheckMatchedLines(JsonElement lines, string field, int lineCount, string side, List<string> errors)
    {
        if (lines.ValueKind != JsonValueKind.Array)
        {
            errors.Add($"\"{field}\" phải là một mảng (JSON array).");
            return;
        }

        var i = 0;
        foreach (var item in lines.EnumerateArray())
        {
            i++;
            if (item.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"{field}[{i}] phải là object chỉ có \"from_line\" và \"to_line\".");
                continue;
            }

            var names = item.EnumerateObject().Select(p => p.Name).ToList();
            var missing = RangeFields.Where(f => !names.Contains(f)).ToList();
            var extra = names.Distinct().Where(n => !RangeFields.Contains(n)).ToList();
            if (missing.Count > 0 || extra.Count > 0 || names.Count != 2)
            {
                foreach (var name in missing) errors.Add($"{field}[{i}] thiếu trường \"{name}\".");
                foreach (var name in extra) errors.Add($"{field}[{i}] thừa trường \"{name}\".");
                if (missing.Count == 0 && extra.Count == 0)
                    errors.Add($"{field}[{i}] phải có đúng 2 trường \"from_line\" và \"to_line\".");
                continue;
            }

            if (!item.TryGetProperty("from_line", out var from) || from.ValueKind != JsonValueKind.Number
                || !from.TryGetInt32(out var f)
                || !item.TryGetProperty("to_line", out var to) || to.ValueKind != JsonValueKind.Number
                || !to.TryGetInt32(out var t))
            {
                errors.Add($"{field}[{i}] \"from_line\" và \"to_line\" phải là số nguyên.");
                continue;
            }

            if (f < 1 || f > t || t > lineCount)
                errors.Add($"{field}[{i}] = {f}..{t} sai: phải có 1 <= from_line <= to_line <= {lineCount} (số dòng bài {side}).");
        }
    }

    private static void CheckExplanation(JsonElement explanation, List<string> errors)
    {
        if (explanation.ValueKind != JsonValueKind.String)
        {
            errors.Add("\"ai_explanation\" phải là chuỗi.");
            return;
        }

        var text = explanation.GetString()!;
        if (string.IsNullOrWhiteSpace(text))
        {
            errors.Add("\"ai_explanation\" không được rỗng.");
            return;
        }

        var invalid = text.EnumerateRunes().Where(r => !IsAllowedRune(r)).Distinct().ToList();
        if (invalid.Count > 0)
        {
            var shown = string.Concat(invalid.Take(5).Select(r => r.ToString()));
            errors.Add($"\"ai_explanation\" lẫn ký tự ngoài bảng chữ Latin/tiếng Việt: \"{shown}\".");
        }
    }

    // Cho phép chữ Latin (kể cả tiếng Việt có dấu), số, khoảng trắng, dấu câu và ký hiệu code.
    // Mọi chữ nước ngoài (CJK, Hàn, Nhật, Nga, Ả Rập, Thái...) đều bị từ chối.
    private static bool IsAllowedRune(Rune r)
    {
        var v = r.Value;
        if (v is >= 0x20 and <= 0x7E) return true; // Latin cơ bản, số, dấu câu, ký hiệu code
        if (Rune.IsWhiteSpace(r)) return true;
        if (v is >= 0x00C0 and <= 0x00FF && Rune.IsLetter(r)) return true; // Latin-1
        if (v is >= 0x0100 and <= 0x024F) return true; // Latin Extended-A/B
        if (v is >= 0x0300 and <= 0x036F) return true; // dấu tổ hợp khi tiếng Việt bị tách (NFD)
        if (v is >= 0x1E00 and <= 0x1EFF) return true; // Latin Extended Additional (chữ Việt)
        return v switch
        {
            >= 0x2010 and <= 0x2015 => true, // gạch ngang – —
            >= 0x2018 and <= 0x201E => true, // nháy cong “ ” ‘ ’
            0x2022 or 0x2026 or 0x00B7 => true, // • … ·
            >= 0x2190 and <= 0x21FF => true, // mũi tên → ← ↑ ↓
            >= 0x2260 and <= 0x2265 => true, // ≠ ≤ ≥
            0x00B1 or 0x00D7 or 0x00F7 or 0x2212 or 0x2248 or 0x221E => true, // ± × ÷ − ≈ ∞
            _ => false,
        };
    }
}
