using CodeSimilarity.AiHarness.Tools;
using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;
using Xunit;

namespace CodeSimilarity.AiHarness.Tests;

public class SimilarSnippetToolTests
{
    [Theory]
    [InlineData("\r\n")]
    [InlineData("\n")]
    [InlineData("\r")]
    public void Read_PreservesOffsetsAndRequestedOrder(string newline)
    {
        var a = new Submission("A", "😀abc" + newline + "xyz");
        var b = new Submission("B", "//" + newline + "1234" + newline + "567");
        var region = new MatchedRegion(new(1, 3, 2, 3), new(2, 2, 3, 2));
        var match = new PairMatch("A", "B", 0.75, [region]);
        var pair = Assert.Single(SimilarSnippetTool.Read(b, a, match));
        Assert.Equal(new SourceSnippet("B", region.SubmissionB, "234" + newline + "5"), pair.A);
        Assert.Equal(new SourceSnippet("A", region.SubmissionA, "abc" + newline + "xy"), pair.B);
    }

    [Theory]
    [InlineData(SourceLanguage.Python, "def total(n):\n    result = 0\n    for i in range(n):\n        result += i * i\n    return result")]
    [InlineData(SourceLanguage.Cpp, "int total(int n) {\n int result = 0;\n for (int i=0; i<n; i++) result += i*i;\n return result;\n}")]
    public void Read_UsesActualDetectorRanges(SourceLanguage language, string source)
    {
        var a = new Submission("A", source);
        var b = new Submission("B", "\n\n" + source);
        var match = Assert.Single(new WinnowingDetector().Detect(language, "", [b, a]));
        var snippets = SimilarSnippetTool.Read(a, b, match);
        Assert.NotEmpty(snippets);
        Assert.Equal(match.MatchedRegions.Count, snippets.Count);
        Assert.All(snippets, pair =>
        {
            Assert.False(string.IsNullOrWhiteSpace(pair.A.Text));
            Assert.Contains(pair.A.Text, source);
            Assert.Equal(pair.A.Text, pair.B.Text);
            Assert.Equal(pair.A.Range.FromLine + 2, pair.B.Range.FromLine);
        });
    }

    [Theory]
    [InlineData(0, 1, 1, 2)]
    [InlineData(1, 1, 1, 5)]
    [InlineData(1, 3, 1, 2)]
    [InlineData(1, 2, 1, 2)]
    public void Read_RejectsInvalidRange(int line, int column, int endLine, int endColumn)
    {
        var match = new PairMatch("A", "B", 0, [new(new(line, column, endLine, endColumn), new(1, 1, 1, 2))]);
        Assert.ThrowsAny<ArgumentException>(() => SimilarSnippetTool.Read(new("A", "abc"), new("B", "abc"), match));
    }

    [Fact]
    public void Read_DistinguishesEmptyMatchFromWrongSubmissions()
    {
        var match = new PairMatch("A", "B", 0, []);
        Assert.Empty(SimilarSnippetTool.Read(new("A", ""), new("B", ""), match));
        Assert.Throws<ArgumentException>(() => SimilarSnippetTool.Read(new("A", ""), new("C", ""), match));
    }
}
