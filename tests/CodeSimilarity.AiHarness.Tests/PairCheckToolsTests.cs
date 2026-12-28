using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.AIHarness.Tools;

namespace CodeSimilarity.AiHarness.Tests;

public class PairCheckToolsTests
{
    private const string CodeA = "int a = 1;\nint b = 2;\nint c = a + b;\nreturn c;";
    private const string CodeB = "int x = 1;\r\nint y = 2;\r\nint z = x + y;";

    public static PairCheckRequest Request(string? template = "int main() {}") =>
        new("A.cpp", "B.cpp", CodeA, CodeB, 60, [new LineRange(2, 3)], [new LineRange(1, 2)], template, "cpp");

    private static ScanSessionContext Class() => new("scan-1", "problem_1", SourceLanguage.Cpp, null,
    [
        new SessionSubmission("A.cpp", CodeA),
        new SessionSubmission("B.cpp", CodeB),
        new SessionSubmission("C.cpp", "int q = a + b;"),
        new SessionSubmission("D.cpp", "print(1);"),
    ]);

    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement;

    [Fact]
    public void Definitions_WithoutClass_HasTwoTools()
    {
        var names = new PairCheckTools(Request(), null).Definitions.Select(d => d.Function.Name);
        Assert.Equal([SimilarSnippetTool.ToolName, TemplateCodeTool.ToolName], names);
    }

    [Fact]
    public void Definitions_WithClass_AddsFrequencyTool()
    {
        var names = new PairCheckTools(Request(), Class()).Definitions.Select(d => d.Function.Name);
        Assert.Contains(ClassFrequencyTool.ToolName, names);
        Assert.Equal(3, names.Count());
    }

    [Fact]
    public void SimilarSnippets_ReturnsNumberedLinesOfBothSegments()
    {
        var result = Parse(new PairCheckTools(Request(), null).Execute(SimilarSnippetTool.ToolName, "{}"));

        var a = result.GetProperty("bai_a")[0];
        Assert.Equal(2, a.GetProperty("from_line").GetInt32());
        Assert.Equal(3, a.GetProperty("to_line").GetInt32());
        Assert.Equal("2: int b = 2;\n3: int c = a + b;", a.GetProperty("code").GetString());
        var b = result.GetProperty("bai_b")[0];
        Assert.Equal("1: int x = 1;\n2: int y = 2;", b.GetProperty("code").GetString());
    }

    [Fact]
    public void SimilarSnippets_RangeBeyondFile_IsClamped()
    {
        var request = Request() with { SegmentsA = [new LineRange(3, 99)] };
        var a = Parse(new PairCheckTools(request, null).Execute(SimilarSnippetTool.ToolName, "{}")).GetProperty("bai_a")[0];
        Assert.Equal(4, a.GetProperty("to_line").GetInt32());
    }

    [Fact]
    public void TemplateCode_ReturnsTemplateOrNoTemplateMessage()
    {
        Assert.Contains("int main() {}", new PairCheckTools(Request(), null).Execute(TemplateCodeTool.ToolName, "{}"));
        var none = new PairCheckTools(Request(template: null), null).Execute(TemplateCodeTool.ToolName, "{}");
        Assert.Contains("không có code mẫu", none);
    }

    [Fact]
    public void ClassFrequency_AlsoInOtherSubmissions_ReturnsCountAndRatio()
    {
        // "a + b" có ở bài A và bài C
        var result = Parse(new PairCheckTools(Request(), Class()).Execute(ClassFrequencyTool.ToolName, """{"code_snippet":"a + b;"}"""));

        Assert.Equal(1, result.GetProperty("so_bai_khac_chua_doan_nay").GetInt32());
        Assert.Equal(2, result.GetProperty("so_bai_chua_doan_nay").GetInt32());
        Assert.Equal(4, result.GetProperty("tong_so_bai").GetInt32());
        Assert.Equal(0.5, result.GetProperty("ty_le").GetDouble());
    }

    [Fact]
    public void ClassFrequency_OnlyInThePair_SaysNotCommon_WithoutRatio()
    {
        // Lớp 3 bài, đoạn có ở đúng hai bài đang so: 2/3 = 67% nhưng không phải đoạn phổ biến
        var pair = Request() with { CodeB = CodeA };
        var session = new ScanSessionContext("scan-1", "problem_1", SourceLanguage.Cpp, null,
            [new SessionSubmission("A.cpp", CodeA), new SessionSubmission("B.cpp", CodeA), new SessionSubmission("C.cpp", "print(1);")]);

        var result = Parse(new PairCheckTools(pair, session).Execute(ClassFrequencyTool.ToolName, """{"code_snippet":"int c = a + b;"}"""));

        Assert.Equal(0, result.GetProperty("so_bai_khac_chua_doan_nay").GetInt32());
        Assert.False(result.TryGetProperty("ty_le", out _));
        Assert.Contains("KHÔNG phải đoạn phổ biến", result.GetProperty("ghi_chu").GetString());
    }

    [Theory]
    [InlineData("dem_tan_suat_ca_lop", "{not json")]
    [InlineData("dem_tan_suat_ca_lop", "{}")]
    [InlineData("tool_khong_ton_tai", "{}")]
    public void BadCalls_ReturnErrorTextInsteadOfThrowing(string name, string args)
    {
        var text = new PairCheckTools(Request(), Class()).Execute(name, args);
        Assert.StartsWith("LỖI", text);
    }

    [Fact]
    public void ClassFrequency_WithoutClassData_ReturnsError()
    {
        var text = new PairCheckTools(Request(), null).Execute(ClassFrequencyTool.ToolName, """{"code_snippet":"x"}""");
        Assert.StartsWith("LỖI", text);
    }
}
