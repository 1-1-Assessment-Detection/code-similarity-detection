using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

public class PromptLibraryTests
{
    [Fact]
    public void PairCheckV2_LoadsAllParts()
    {
        var prompt = PairCheckPrompt.Load("v2");

        Assert.Equal("v2", prompt.Version);
        Assert.Contains("{NONCE}", prompt.System);
        Assert.Contains("{CODE_A}", prompt.User);
    }

    [Fact]
    public void PairCheckV3_English_HasSamePlaceholdersAsV2()
    {
        var v2 = PairCheckPrompt.Load("v2");
        var v3 = PairCheckPrompt.Load("v3");
        string[] Holes(string text) => System.Text.RegularExpressions.Regex.Matches(text, @"\{[A-Z_]+\}")
            .Select(m => m.Value).Distinct().Order().ToArray();

        Assert.Equal(Holes(v2.System), Holes(v3.System));
        Assert.Equal(Holes(v2.User), Holes(v3.User));
        // Vẫn dặn AI dùng đúng tên 3 công cụ và giải thích bằng tiếng Việt
        foreach (var tool in new[] { "xem_doan_giong", "xem_code_mau_giang_vien", "dem_tan_suat_ca_lop" })
            Assert.Contains(tool, v3.System);
        Assert.Contains("Vietnamese", v3.System);
    }

    [Fact]
    public void PairCheckV3_AsksForLinesB() => Assert.True(PairCheckPrompt.Load("v3").HasLinesB);

    // Bản đang chạy thật phải trả cả dòng của bài B để FE tô được bài B
    [Fact]
    public void CurrentVersion_AsksForLinesB() => Assert.True(PairCheckPrompt.Load(PairCheckPrompt.CurrentVersion).HasLinesB);

    [Fact]
    public void PairCheckV4_AsksForLinesB() => Assert.True(PairCheckPrompt.Load("v4").HasLinesB);

    // v4 = nguyên văn v2, chỉ khác phần định dạng trả lời (thêm matched_lines_b)
    [Fact]
    public void PairCheckV4_IsV2WithOnlyResponseFormatChanged()
    {
        var v2 = PairCheckPrompt.Load("v2");
        var v4 = PairCheckPrompt.Load("v4");
        const string format = "ĐỊNH DẠNG TRẢ LỜI";

        Assert.Equal(v2.User, v4.User);
        Assert.Equal(v2.System[..v2.System.IndexOf(format)], v4.System[..v4.System.IndexOf(format)]);
        Assert.Contains("\"matched_lines_b\"", v4.System[v4.System.IndexOf(format)..]);
    }

    [Fact]
    public void PairCheckV2_DoesNotAskForLinesB() => Assert.False(PairCheckPrompt.Load("v2").HasLinesB);

    [Fact]
    public void PairCheckV1_IsKeptForHistory()
    {
        Assert.Contains("risk_level", PromptLibrary.Load("PairCheck/v1/system.txt"));
    }

    [Fact]
    public void TemplateDetection_LoadsSystemAndUser()
    {
        Assert.Contains("{NONCE}", PromptLibrary.Load("TemplateDetection/system.txt"));
        Assert.Contains("{CANDIDATES}", PromptLibrary.Load("TemplateDetection/user.txt"));
    }

    [Fact]
    public void UnknownPrompt_Throws()
    {
        Assert.Throws<FileNotFoundException>(() => PairCheckPrompt.Load("v99"));
    }
}
