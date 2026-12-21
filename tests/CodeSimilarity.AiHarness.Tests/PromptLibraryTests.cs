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
