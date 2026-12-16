using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.AIHarness.Tools;
using CodeSimilarity.Matching;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;

namespace CodeSimilarity.AiHarness.Tests;

public class SimilarSnippetToolTests
{
    [Theory]
    [InlineData("\r\n")]
    [InlineData("\n")]
    [InlineData("\r")]
    public void Read_PreservesOffsetsAndRequestedOrder(string newline)
    {
        var a = new SessionSubmission("A", "😀abc" + newline + "xyz");
        var b = new SessionSubmission("B", "//" + newline + "1234" + newline + "567");
        var spanA = new CodeSpan(1, 2, 2, 2);
        var spanB = new CodeSpan(2, 1, 3, 1);

        var result = SimilarSnippetTool.Read(b, [spanB], a, [spanA]);

        Assert.Equal(new SourceSnippet("B", spanB, "234" + newline + "5"), Assert.Single(result.A));
        Assert.Equal(new SourceSnippet("A", spanA, "abc" + newline + "xy"), Assert.Single(result.B));
    }

    [Theory]
    [InlineData("python", "def total(n):\n    s = \"héllo\"\n    result = 0\n    for i in range(n):\n        result += i * i\n    return result")]
    [InlineData("cpp", "int total(int n) {\n string s = \"héllo\";\n int result = 0;\n for (int i=0; i<n; i++) result += i*i;\n return result;\n}")]
    public void Read_UsesActualWinnowingSpans(string language, string source)
    {
        var shifted = "\n\n" + source;
        var match = WinnowingMatcher.Compare(Tokenizer.Tokenize(source, language), Tokenizer.Tokenize(shifted, language));

        var result = SimilarSnippetTool.Read(new("A", source), match.SpansA, new("B", shifted), match.SpansB);

        Assert.NotEmpty(result.A);
        Assert.Equal(result.A.Select(s => s.Text), result.B.Select(s => s.Text));
        Assert.All(result.A, s => Assert.Contains(s.Text, source));
        Assert.Contains(result.A, s => s.Text.Contains("héllo"));
        Assert.All(result.A.Zip(result.B), p => Assert.Equal(p.First.Span.StartLine + 2, p.Second.Span.StartLine));
    }

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(1, 0, 1, 4)]
    [InlineData(1, 2, 1, 1)]
    [InlineData(1, 1, 1, 1)]
    [InlineData(1, -1, 1, 1)]
    public void Read_RejectsInvalidSpan(int line, int column, int endLine, int endColumn)
    {
        var span = new CodeSpan(line, column, endLine, endColumn);
        Assert.ThrowsAny<ArgumentException>(() => SimilarSnippetTool.Read(new("A", "abc"), [span], new("B", "abc"), []));
    }

    [Fact]
    public void Read_DistinguishesEmptyMatchFromSameSubmission()
    {
        var result = SimilarSnippetTool.Read(new("A", ""), [], new("B", ""), []);
        Assert.Empty(result.A);
        Assert.Empty(result.B);
        Assert.Throws<ArgumentException>(() => SimilarSnippetTool.Read(new("A", ""), [], new("A", ""), []));
    }
}
