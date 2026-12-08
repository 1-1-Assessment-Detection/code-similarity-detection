using CodeSimilarity.AiHarness.Models;
using CodeSimilarity.AiHarness.Tools;
using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;
using Xunit;

namespace CodeSimilarity.AiHarness.Tests;

public class TemplateCodeToolTests
{
    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (Directory.Exists(Path.Combine(dir.FullName, "datasets", "code_templates")))
                return dir.FullName;
        throw new DirectoryNotFoundException("Template catalog not found in checkout.");
    }

    [Theory]
    [InlineData("1-two-sum", SourceLanguage.Python, "1-two-sum.py")]
    [InlineData("1", SourceLanguage.Cpp, "1-two-sum.cpp")]
    [InlineData("2-valid-parentheses", SourceLanguage.Python, "2-valid-parentheses.py")]
    public void Read_ReturnsExactCatalogFile(string assignment, SourceLanguage language, string file)
    {
        var root = RepoRoot();
        var session = new ScanSessionContext("scan", assignment, language, "  ", []);
        var expected = File.ReadAllText(Path.Combine(root, "datasets", "code_templates", "templates", file));
        Assert.Equal(expected, TemplateCodeTool.Read(session, root));
    }

    [Theory]
    [InlineData("1-two-sum")]
    [InlineData("999-not-in-catalog")]
    public void Read_PrefersTemplateSentWithScan(string assignment)
    {
        const string sent = "class Solution:\n    def solve(self):\n        pass";
        var session = new ScanSessionContext("scan", assignment, SourceLanguage.Python, sent, []);
        Assert.Equal(sent, TemplateCodeTool.Read(session, "missing-root"));
    }

    [Theory]
    [InlineData(SourceLanguage.Python)]
    [InlineData(SourceLanguage.Cpp)]
    public void Read_ReturnsNullForMissingCountPrimesTemplate(SourceLanguage language)
    {
        var session = new ScanSessionContext("scan", "204-count-primes", language, null, []);
        Assert.Null(TemplateCodeTool.Read(session, RepoRoot()));
    }

    [Theory]
    [InlineData("../source_code/file")]
    [InlineData("1-*")]
    [InlineData("")]
    public void Read_RejectsInvalidAssignment(string assignment)
    {
        var session = new ScanSessionContext("scan", assignment, SourceLanguage.Python, null, []);
        Assert.ThrowsAny<ArgumentException>(() => TemplateCodeTool.Read(session, RepoRoot()));
    }

    [Fact]
    public void Read_TemplateMasksSharedSkeletonPairInPythonDataset()
    {
        var root = RepoRoot();
        var template = TemplateCodeTool.Read(new ScanSessionContext("scan", "1", SourceLanguage.Python, null, []), root)!;
        var folder = Path.Combine(root, "datasets", "week-03", "python", "original");
        Submission[] pair = [new("PY-W3-02", File.ReadAllText(Path.Combine(folder, "two-sum-02.py"))),
                             new("PY-W3-03", File.ReadAllText(Path.Combine(folder, "two-sum-03.py")))];
        Assert.All(pair, item => Assert.NotEmpty(TemplateFilter.Filter(item.SourceCode, template, SourceLanguage.Python).IgnoredRegions));
        var detector = new WinnowingDetector();
        Assert.True(detector.Detect(SourceLanguage.Python, template, pair).Single().SimilarityScore
                    < detector.Detect(SourceLanguage.Python, "", pair).Single().SimilarityScore);
    }

    [Fact]
    public void Read_RejectsInvalidLanguage()
    {
        var session = new ScanSessionContext("scan", "1-two-sum", (SourceLanguage)999, null, []);
        Assert.Throws<ArgumentOutOfRangeException>(() => TemplateCodeTool.Read(session, RepoRoot()));
    }
}
