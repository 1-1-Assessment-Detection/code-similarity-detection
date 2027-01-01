using System.Text.Json;
using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

public class SelfCheckTests
{
    private const int LinesA = 5;

    // Câu hợp lệ chứa đủ dấu tiếng Việt: nặng, hỏi, ngã, mũ, móc, chữ đ; kèm ký hiệu code và dấu câu.
    private const string VietnameseExplanation =
        "Hai bài có logic trùng khớp: cùng dùng vector<int> trong vòng lặp for, gọi hàm qua con trỏ -> và phép ::; " +
        "chỉ khác tên biến, rất có thể sinh viên đã sao chép bài của nhau rồi sửa đổi nhỏ. " +
        "“Đây” — dấu hiệu tương tự đáng chú ý – người chấm nên xem lại → cần kiểm tra kỹ.";

    private static string Json(
        string riskJson = "\"medium\"",
        string matchedLinesJson = """[{"from_line":2,"to_line":4}]""",
        string explanation = VietnameseExplanation) =>
        $$"""{"risk_level":{{riskJson}},"matched_lines":{{matchedLinesJson}},"ai_explanation":{{JsonSerializer.Serialize(explanation)}}}""";

    private static IReadOnlyList<string> Validate(string json, int lineCountA = LinesA, int lineCountB = LinesA) =>
        SelfCheck.Validate(json, lineCountA, lineCountB);

    // 1. Hợp lệ
    [Fact]
    public void Valid_WithMatchedLines_HasNoErrors()
    {
        Assert.Empty(Validate(Json()));

        // Chắc chắn câu mẫu thật sự có đủ các dấu tiếng Việt cần kiểm.
        Assert.Contains("đ", VietnameseExplanation);
        Assert.Contains("ặ", VietnameseExplanation); // nặng
        Assert.Contains("ỏ", VietnameseExplanation); // hỏi
        Assert.Contains("ã", VietnameseExplanation); // ngã
        Assert.Contains("ấ", VietnameseExplanation); // mũ
        Assert.Contains("ơ", VietnameseExplanation); // móc
        Assert.Contains("ư", VietnameseExplanation);
    }

    [Fact]
    public void Valid_WithEmptyMatchedLines_HasNoErrors()
    {
        Assert.Empty(Validate(Json("\"low\"", "[]")));
    }

    [Fact]
    public void Valid_LineRangeUsesLineCountA_NotLineCountB()
    {
        var json = Json(matchedLinesJson: """[{"from_line":1,"to_line":5}]""");
        Assert.Empty(SelfCheck.Validate(json, lineCountA: 5, lineCountB: 1));
    }

    // 2. JSON hỏng / rỗng / không phải object
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyJson_IsRejected(string json)
    {
        var error = Assert.Single(Validate(json));
        Assert.Contains("rỗng", error);
    }

    [Fact]
    public void NullJson_IsRejected()
    {
        var error = Assert.Single(Validate(null!));
        Assert.Contains("rỗng", error);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("not-json")]
    [InlineData("""{"risk_level":}""")]
    public void InvalidJson_IsRejected(string json)
    {
        var error = Assert.Single(Validate(json));
        Assert.Contains("không phải JSON hợp lệ", error);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("\"text\"")]
    [InlineData("null")]
    [InlineData("123")]
    public void NonObjectRoot_IsRejected(string json)
    {
        var error = Assert.Single(Validate(json));
        Assert.Contains("đối tượng JSON", error);
    }

    [Theory]
    [InlineData("""{"matched_lines":[{"from_line":2,"to_line":4}],"ai_explanation":"Hai bài giống nhau."}""", "risk_level")]
    [InlineData("""{"risk_level":"low","ai_explanation":"Hai bài giống nhau."}""", "matched_lines")]
    [InlineData("""{"risk_level":"low","matched_lines":[]}""", "ai_explanation")]
    public void MissingRootField_IsRejected(string json, string field)
    {
        var error = Assert.Single(Validate(json));
        Assert.Contains("Thiếu trường", error);
        Assert.Contains(field, error);
    }

    [Theory]
    [InlineData("""[{"from_line":2}]""", "to_line")]
    [InlineData("""[{"to_line":4}]""", "from_line")]
    public void MissingMatchedLineField_IsRejected(string matchedLinesJson, string field)
    {
        var error = Assert.Single(Validate(Json(matchedLinesJson: matchedLinesJson)));
        Assert.Contains("matched_lines[1]", error);
        Assert.Contains("thiếu trường", error);
        Assert.Contains(field, error);
    }

    // 3. risk_level sai
    [Theory]
    [InlineData("\"very_high\"")]
    [InlineData("\"HIGH\"")]
    [InlineData("1")]
    public void InvalidRiskLevel_IsRejected(string riskJson)
    {
        var error = Assert.Single(Validate(Json(riskJson)));
        Assert.Contains("risk_level", error);
        Assert.Contains("\"low\"", error);
    }

    // 4. Dòng vượt lineCountA
    [Fact]
    public void ToLineBeyondLineCountA_IsRejected()
    {
        var error = Assert.Single(Validate(Json(matchedLinesJson: """[{"from_line":2,"to_line":6}]""")));
        Assert.Contains("matched_lines[1]", error);
        Assert.Contains("to_line <= 5", error);
    }

    [Fact]
    public void ToLineBeyondGivenLineCountA_IsRejected()
    {
        var error = Assert.Single(SelfCheck.Validate(
            Json(matchedLinesJson: """[{"from_line":8,"to_line":11}]"""), lineCountA: 10, lineCountB: 100));
        Assert.Contains("matched_lines[1]", error);
        Assert.Contains("to_line <= 10", error);
    }

    // 5. from_line = 0 hoặc âm
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void FromLineNotPositive_IsRejected(int fromLine)
    {
        var matchedLinesJson = $$"""[{"from_line":{{fromLine}},"to_line":3}]""";
        var error = Assert.Single(Validate(Json(matchedLinesJson: matchedLinesJson)));
        Assert.Contains("matched_lines[1]", error);
        Assert.Contains("1 <= from_line", error);
    }

    // 6. from_line > to_line
    [Fact]
    public void FromLineGreaterThanToLine_IsRejected()
    {
        var error = Assert.Single(Validate(Json(matchedLinesJson: """[{"from_line":4,"to_line":2}]""")));
        Assert.Contains("matched_lines[1]", error);
        Assert.Contains("from_line <= to_line", error);
    }

    // 7. matched_lines không phải danh sách
    [Theory]
    [InlineData("{}")]
    [InlineData("\"1..3\"")]
    [InlineData("null")]
    public void MatchedLinesNotArray_IsRejected(string matchedLinesJson)
    {
        var error = Assert.Single(Validate(Json(matchedLinesJson: matchedLinesJson)));
        Assert.Contains("matched_lines", error);
        Assert.Contains("mảng", error);
    }

    [Theory]
    [InlineData("[1]")]
    [InlineData("""["1..3"]""")]
    [InlineData("[null]")]
    public void MatchedLineNotObject_IsRejected(string matchedLinesJson)
    {
        var error = Assert.Single(Validate(Json(matchedLinesJson: matchedLinesJson)));
        Assert.Contains("matched_lines[1]", error);
        Assert.Contains("object", error);
    }

    // 8. Thừa trường và sai kiểu số
    [Fact]
    public void ExtraRootField_IsRejected()
    {
        var json = $$"""{"risk_level":"medium","matched_lines":[],"ai_explanation":{{JsonSerializer.Serialize(VietnameseExplanation)}},"extra_field":1}""";
        var error = Assert.Single(Validate(json));
        Assert.Contains("Thừa trường", error);
        Assert.Contains("extra_field", error);
    }

    [Fact]
    public void ExtraMatchedLineField_IsRejected()
    {
        var error = Assert.Single(Validate(Json(matchedLinesJson: """[{"from_line":1,"to_line":2,"note":"x"}]""")));
        Assert.Contains("matched_lines[1]", error);
        Assert.Contains("thừa trường", error);
        Assert.Contains("note", error);
    }

    [Theory]
    [InlineData("""[{"from_line":1.5,"to_line":2}]""")]
    [InlineData("""[{"from_line":1,"to_line":2.0}]""")]
    [InlineData("""[{"from_line":"1","to_line":2}]""")]
    [InlineData("""[{"from_line":1,"to_line":null}]""")]
    public void MatchedLineFieldsMustBeIntegers_IsRejected(string matchedLinesJson)
    {
        var error = Assert.Single(Validate(Json(matchedLinesJson: matchedLinesJson)));
        Assert.Contains("matched_lines[1]", error);
        Assert.Contains("from_line", error);
        Assert.Contains("to_line", error);
        Assert.Contains("số nguyên", error);
    }

    // 9. ai_explanation rỗng hoặc lẫn chữ nước ngoài
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyExplanation_IsRejected(string explanation)
    {
        var error = Assert.Single(Validate(Json(explanation: explanation)));
        Assert.Contains("ai_explanation", error);
        Assert.Contains("rỗng", error);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("123")]
    [InlineData("[]")]
    public void NonStringExplanation_IsRejected(string explanationJson)
    {
        var json = $$"""{"risk_level":"low","matched_lines":[],"ai_explanation":{{explanationJson}}}""";
        var error = Assert.Single(Validate(json));
        Assert.Contains("ai_explanation", error);
        Assert.Contains("chuỗi", error);
    }

    [Theory]
    [InlineData("这段代码完全相同。", "这")] // Trung Quốc
    [InlineData("이 코드는 완전히 같습니다.", "이")] // Hàn Quốc
    [InlineData("このコードは同じです。", "こ")] // Nhật
    [InlineData("этот код одинаковый", "э")] // Nga
    [InlineData("هذا الكود متطابق", "ه")] // Ả Rập
    [InlineData("โค้ดนี้เหมือนกัน", "โ")] // Thái
    public void ExplanationWithForeignScript_IsRejected(string foreign, string firstForeignChar)
    {
        var error = Assert.Single(Validate(Json(explanation: "Hai bài giống nhau: " + foreign)));
        Assert.Contains("ai_explanation", error);
        Assert.Contains("bảng chữ Latin", error);
        Assert.Contains(firstForeignChar, error, StringComparison.Ordinal);
    }

    // matched_lines_b (prompt v3): dòng của bài B, kiểm theo số dòng bài B
    private const int LinesB = 3;

    private static string JsonWithB(string linesBJson) =>
        $$"""{"risk_level":"medium","matched_lines":[{"from_line":2,"to_line":4}],"matched_lines_b":{{linesBJson}},"ai_explanation":{{JsonSerializer.Serialize(VietnameseExplanation)}}}""";

    private static IReadOnlyList<string> ValidateWithB(string json) =>
        SelfCheck.Validate(json, LinesA, LinesB, requireLinesB: true);

    [Fact]
    public void LinesB_Valid_HasNoErrors() =>
        Assert.Empty(ValidateWithB(JsonWithB("""[{"from_line":1,"to_line":3}]""")));

    [Fact]
    public void LinesB_EmptyArray_IsValid() =>
        Assert.Empty(ValidateWithB(JsonWithB("[]")));

    [Fact]
    public void LinesB_Missing_WhenRequired_ReportsMissingField()
    {
        var error = Assert.Single(ValidateWithB(Json()));
        Assert.Equal("Thiếu trường \"matched_lines_b\".", error);
    }

    [Fact]
    public void LinesB_OutOfRangeOfB_ReportsBLineCount()
    {
        // 4..5 vẫn nằm trong bài A (5 dòng) nhưng vượt bài B (3 dòng)
        var error = Assert.Single(ValidateWithB(JsonWithB("""[{"from_line":4,"to_line":5}]""")));
        Assert.Contains("matched_lines_b[1]", error);
        Assert.Contains("<= 3 (số dòng bài B)", error);
    }

    [Fact]
    public void LinesB_NotRequired_IsExtraField()
    {
        var error = Assert.Single(Validate(JsonWithB("[]")));
        Assert.Equal("Thừa trường \"matched_lines_b\".", error);
    }

    // similarity_percent (prompt v5): số nguyên 0-100 và phải khớp mức nghi vấn
    private static IReadOnlyList<string> ValidatePercent(string risk, string? percent) => SelfCheck.Validate(
        "{\"risk_level\":\"" + risk + "\"," + (percent == null ? "" : $"\"similarity_percent\":{percent},")
        + "\"matched_lines\":[],\"ai_explanation\":\"ổn\"}", LinesA, LinesB, requirePercent: true);

    [Theory]
    [InlineData("low", "0")]
    [InlineData("low", "49")]
    [InlineData("medium", "50")]
    [InlineData("medium", "69")]
    [InlineData("high", "70")]
    [InlineData("high", "100")]
    public void Percent_InsideItsLevel_IsValid(string risk, string percent) => Assert.Empty(ValidatePercent(risk, percent));

    [Theory]
    [InlineData("low", "50")]
    [InlineData("medium", "49")]
    [InlineData("medium", "70")]
    [InlineData("high", "69")]
    public void Percent_OutsideItsLevel_IsRejected(string risk, string percent) =>
        Assert.Contains("không khớp", Assert.Single(ValidatePercent(risk, percent)));

    [Theory]
    [InlineData("high", "101")]
    [InlineData("low", "-1")]
    [InlineData("high", "90.5")]
    [InlineData("high", "\"90\"")]
    [InlineData("high", "null")]
    public void Percent_NotAnIntegerFrom0To100_IsRejected(string risk, string percent) =>
        Assert.Contains("số nguyên từ 0 đến 100", Assert.Single(ValidatePercent(risk, percent)));

    [Fact]
    public void Percent_Missing_IsRejected() =>
        Assert.Equal("Thiếu trường \"similarity_percent\".", Assert.Single(ValidatePercent("high", null)));
}
