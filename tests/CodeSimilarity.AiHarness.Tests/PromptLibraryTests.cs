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
        Assert.Contains("{ERRORS}", prompt.Retry);
        Assert.False(string.IsNullOrWhiteSpace(prompt.FinalAnswer));
    }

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
