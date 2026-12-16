using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.AIHarness.Tools;

namespace CodeSimilarity.AiHarness.Tests;

public class TemplateCodeToolTests
{
    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (Directory.Exists(Path.Combine(dir.FullName, "dataset", "python")))
                return dir.FullName;
        throw new DirectoryNotFoundException("Template catalog not found in checkout.");
    }

    [Theory]
    [InlineData("problem_1", SourceLanguage.Python, "python/problem_1/template.py")]
    [InlineData("problem_2", SourceLanguage.Cpp, "cplusplus/problem_2/template.cpp")]
    public void Read_ReturnsExactCatalogFile(string assignment, SourceLanguage language, string file)
    {
        var root = RepoRoot();
        var session = new ScanSessionContext("scan", assignment, language, "  ", []);
        var expected = File.ReadAllText(Path.Combine(root, "dataset", file));
        Assert.Equal(expected, TemplateCodeTool.Read(session, root));
    }

    [Theory]
    [InlineData("problem_1")]
    [InlineData("not-in-catalog")]
    public void Read_PrefersTemplateSentWithScan(string assignment)
    {
        const string sent = "class Solution:\n    def solve(self):\n        pass";
        var session = new ScanSessionContext("scan", assignment, SourceLanguage.Python, sent, []);
        Assert.Equal(sent, TemplateCodeTool.Read(session, "missing-root"));
    }

    [Fact]
    public void Read_ReturnsNullForExerciseWithoutTemplate()
    {
        var session = new ScanSessionContext("scan", "problem_999", SourceLanguage.Cpp, null, []);
        Assert.Null(TemplateCodeTool.Read(session, RepoRoot()));
    }

    [Fact]
    public void Read_ThrowsWhenCatalogMissing()
    {
        var session = new ScanSessionContext("scan", "problem_1", SourceLanguage.Python, null, []);
        Assert.Throws<DirectoryNotFoundException>(() => TemplateCodeTool.Read(session, Path.Combine(RepoRoot(), "no-such-root")));
    }

    [Theory]
    [InlineData("../python/problem_1")]
    [InlineData("problem_*")]
    [InlineData("")]
    public void Read_RejectsInvalidAssignment(string assignment)
    {
        var session = new ScanSessionContext("scan", assignment, SourceLanguage.Python, null, []);
        Assert.ThrowsAny<ArgumentException>(() => TemplateCodeTool.Read(session, RepoRoot()));
    }

    [Fact]
    public void Read_RejectsInvalidLanguage()
    {
        var session = new ScanSessionContext("scan", "problem_1", (SourceLanguage)999, null, []);
        Assert.Throws<ArgumentOutOfRangeException>(() => TemplateCodeTool.Read(session, RepoRoot()));
    }
}
