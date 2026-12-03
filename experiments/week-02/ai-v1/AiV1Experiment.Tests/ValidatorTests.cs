using System.Text.Json.Nodes;
using AiV1Experiment;
using Xunit;

namespace AiV1Experiment.Tests;

/// <summary>Kiểm tra JSON phản hồi, tọa độ và sự nhất quán giữa validator, prompt với schema v1.</summary>
public class ValidatorTests
{
    public const string Valid = "{\"risk_level\":\"high\",\"matched_lines\":[{\"from_line\":1,\"to_line\":2}],\"ai_explanation\":\"Hai đoạn có cấu trúc tương đồng.\"}";

    /// <summary>Sinh phản hồi sai cùng mã lỗi kỳ vọng cho theory kiểm tra validator.</summary>
    public static IEnumerable<object[]> InvalidCases()
    {
        yield return ["", "empty_response"];
        yield return ["  ", "empty_response"];
        yield return ["{broken", "invalid_json"];
        yield return ["[]", "not_object"];
        yield return [Valid.Replace("\"Hai đoạn có cấu trúc tương đồng.\"", "NaN"), "invalid_json"];
        foreach (var text in new[] { "```json\n" + Valid + "\n```", "Kết quả [1]: " + Valid, Valid + " lời cuối", "Kết quả: {broken" })
            yield return [text, "markdown_wrapped"];
        foreach (var (key, value, code) in new (string, string, string)[] {
            ("extra", "1", "extra_field:extra"), ("risk_level", "\"HIGH\"", "invalid_risk_level"),
            ("risk_level", "[]", "invalid_risk_level"), ("ai_explanation", "\"  \"", "invalid_explanation"),
            ("ai_explanation", "7", "invalid_explanation"), ("matched_lines", "{}", "invalid_matched_lines"),
            ("matched_lines", "[{\"from_line\":2,\"to_line\":1}]", "line_range_invalid"),
            ("matched_lines", "[{\"from_line\":0,\"to_line\":1}]", "line_range_invalid"),
            ("matched_lines", "[{\"from_line\":1,\"to_line\":3}]", "line_out_of_range"),
            ("matched_lines", "[{\"from_line\":1}]", "invalid_matched_lines"),
            ("matched_lines", "[{\"from_line\":1,\"to_line\":2,\"extra\":0}]", "invalid_matched_lines") })
        {
            var node = JsonNode.Parse(Valid)!;
            node[key] = JsonNode.Parse(value);
            yield return [node.ToJsonString(), code];
        }
        yield return ["{\"risk_level\":\"high\",\"matched_lines\":[]}", "missing_field:ai_explanation"];
        foreach (var number in new[] { "true", "1.0", "\"1\"", "1e0" })
            yield return [Valid.Replace("\"from_line\":1", "\"from_line\":" + number), "invalid_matched_lines"];
    }

    /// <summary>Kiểm tra mỗi phản hồi sai có mã lỗi kỳ vọng.</summary>
    // Kịch bản: Kiểm tra mỗi phản hồi sai có mã lỗi kỳ vọng.
    [Theory, MemberData(nameof(InvalidCases))]
    public void RejectsInvalidResponse(string text, string code) => Assert.Contains(code, ResponseValidator.Validate(text, 2));

    /// <summary>Kiểm tra phản hồi hợp lệ, khoảng rỗng, JSON quá sâu và JSON sau lời dẫn.</summary>
    // Kịch bản: Kiểm tra phản hồi hợp lệ, khoảng rỗng, JSON quá sâu và JSON sau lời dẫn.
    [Fact]
    public void ValidEmptyAndDeepResponses()
    {
        Assert.Empty(ResponseValidator.Validate(Valid, 2));
        Assert.Empty(ResponseValidator.Validate("{\"risk_level\":\"low\",\"matched_lines\":[],\"ai_explanation\":\"x\"}", 0));
        Assert.Contains("invalid_json", ResponseValidator.Validate(new string('[', 2000) + "0" + new string(']', 2000), 2));
        var (parsed, errors) = ResponseValidator.Parse("Kết quả [1]: " + Valid);
        Assert.Equal("high", parsed!["risk_level"]!.GetValue<string>());
        Assert.Equal(["markdown_wrapped"], errors);
    }

    /// <summary>Kiểm tra khóa JSON trùng được báo bằng mã lỗi thay vì thoát validator.</summary>
    // Kịch bản: Kiểm tra khóa JSON trùng được báo bằng mã lỗi thay vì thoát validator.
    [Fact]
    public void DuplicateKeysAreInvalidJsonNotException()
    {
        string text = "{\"risk_level\":\"low\",\"risk_level\":\"high\",\"matched_lines\":[],\"ai_explanation\":\"x\"}";
        Assert.Contains("invalid_json", ResponseValidator.Validate(text, 2));
    }

    /// <summary>Kiểm tra prompt, schema và validator cùng tuân theo các trường và tọa độ v1.</summary>
    // Kịch bản: Kiểm tra prompt, schema và validator cùng tuân theo các trường và tọa độ v1.
    [Fact]
    public void PromptAndSchemaContract()
    {
        var here = Path.Combine(RepoPaths.FindRoot(), "experiments/week-02/ai-v1");
        var prompt = File.ReadAllText(Path.Combine(here, "prompt", "system-prompt-v1.txt"));
        var schema = JsonNode.Parse(File.ReadAllText(Path.Combine(here, "prompt", "output-schema.json")))!;
        string[] fields = ["risk_level", "matched_lines", "ai_explanation"];
        Assert.Equal(fields.Order(), schema["required"]!.AsArray().Select(x => x!.GetValue<string>()).Order());
        Assert.Equal(fields.Order(), schema["properties"]!.AsObject().Select(x => x.Key).Order());
        Assert.False(schema["additionalProperties"]!.GetValue<bool>());
        Assert.Equal(new[] { "low", "medium", "high" }, schema["properties"]!["risk_level"]!["enum"]!.AsArray().Select(x => x!.GetValue<string>()));
        var ranges = schema["properties"]!["matched_lines"]!;
        Assert.Equal("array", ranges["type"]!.GetValue<string>());
        var item = ranges["items"]!;
        Assert.False(item["additionalProperties"]!.GetValue<bool>());
        Assert.Equal(new[] { "from_line", "to_line" }, item["required"]!.AsArray().Select(x => x!.GetValue<string>()));
        foreach (var field in new[] { "from_line", "to_line" })
        {
            Assert.Equal("integer", item["properties"]![field]!["type"]!.GetValue<string>());
            Assert.Equal(1, item["properties"]![field]!["minimum"]!.GetValue<int>());
        }
        var explanation = schema["properties"]!["ai_explanation"]!;
        Assert.Equal("string", explanation["type"]!.GetValue<string>());
        Assert.Equal(1, explanation["minLength"]!.GetValue<int>());
        Assert.Equal(@"\S", explanation["pattern"]!.GetValue<string>());
        foreach (var value in new[] { "", "  ", "\t\r\n", "Nội dung" })
        {
            var node = JsonNode.Parse(Valid)!;
            node["ai_explanation"] = value;
            Assert.Equal(!string.IsNullOrWhiteSpace(value), ResponseValidator.Validate(node.ToJsonString(), 2).Count == 0);
        }
        foreach (var field in fields.Concat(["JSON", "BÀI A", "tọa độ thuộc bài A", "không phải đáp án"])) Assert.Contains(field, prompt);
        var example = prompt.TrimEnd().Split('\n')[^1];
        Assert.Empty(ResponseValidator.Validate(example, 34));
        Assert.Equal(12, JsonNode.Parse(example)!["matched_lines"]![0]!["from_line"]!.GetValue<int>());
        Assert.Equal(34, JsonNode.Parse(example)!["matched_lines"]![0]!["to_line"]!.GetValue<int>());
    }
}
