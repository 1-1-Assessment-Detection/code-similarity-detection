using CodeSimilarity.AiHarness.Models;
using CodeSimilarity.AiHarness.Tools;
using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;

namespace CodeSimilarity.AiHarness.Tests;

public sealed class AiHarnessCrossCheckTests
{
    private readonly ClassFrequencyTool _frequencyTool = new();

    [Theory]
    [InlineData("1", SourceLanguage.Python, "1-two-sum.py")]
    [InlineData("1-two-sum", SourceLanguage.Cpp, "1-two-sum.cpp")]
    [InlineData("5", SourceLanguage.Cpp, "5-binary-search.cpp")]
    public void TemplateCodeTool_ReadsTemplateNotReferenceSolution(
        string assignmentId,
        SourceLanguage language,
        string fileName)
    {
        var root = ClassFrequencyToolTests.FindRepoRoot();
        var session = new ScanSessionContext("cross-check", assignmentId, language, null, []);

        var template = TemplateCodeTool.Read(session, root);
        var expected = File.ReadAllText(Path.Combine(root, "datasets", "code_templates", "templates", fileName));
        var solution = File.ReadAllText(Path.Combine(root, "datasets", "code_templates", "source_code", fileName));

        Assert.Equal(expected, template);
        Assert.NotEqual(solution, template);
    }

    [Fact]
    public void SimilarSnippetTool_HandlesUtf16AndInvalidInputs()
    {
        var a = new Submission("A", "// chữ Việt\nint x = 1;");
        var b = new Submission("B", "😀x\r\nint x = 1;");
        var region = new MatchedRegion(new(2, 1, 2, 11), new(1, 3, 2, 6));
        var match = new PairMatch("A", "B", 50.0, [region]);

        var reversed = Assert.Single(SimilarSnippetTool.Read(b, a, match));
        Assert.Equal(new SourceSnippet("B", region.SubmissionB, "x\r\nint x"), reversed.A);
        Assert.Equal(new SourceSnippet("A", region.SubmissionA, "int x = 1;"), reversed.B);

        Assert.Throws<ArgumentException>(() => SimilarSnippetTool.Read(a, a, new("A", "A", 100.0, [])));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SimilarSnippetTool.Read(a, b, new("A", "B", 0, [new(new(1, 1, 3, 1), new(1, 1, 1, 2))])));
    }

    [Fact]
    public void Pipeline_CppTwoSum_ConnectsAllTools()
    {
        var root = ClassFrequencyToolTests.FindRepoRoot();
        var submissions = ClassFrequencyToolTests.LoadSubmissions(Path.Combine(root, "datasets", "week-03", "cpp"), "ts-*.cpp");
        var session = new ScanSessionContext("w3-cpp-ts", "1-two-sum", SourceLanguage.Cpp, null, submissions);
        var template = TemplateCodeTool.Read(session, root);
        Assert.NotNull(template);
        session = session with { TemplateCode = template };

        var orig = submissions.Single(item => item.SubmissionId == "ts-orig-01");
        var copy = submissions.Single(item => item.SubmissionId == "ts-copy-06-level-1");
        var match = Assert.Single(new WinnowingDetector().Detect(session.Language, session.TemplateCode ?? "", [orig, copy]));

        var snippets = SimilarSnippetTool.Read(copy, orig, match);
        Assert.NotEmpty(snippets);

        var longest = snippets.OrderByDescending(pair => pair.A.Text.Length).First();
        var index = _frequencyTool.Prepare(session);
        Assert.Equal(["ts-copy-06-level-1", "ts-orig-01"], index.Count(longest.A.Text).MatchedSubmissionIds);
        Assert.Equal(
            ["ts-copy-06-level-1", "ts-copy-07-level-2", "ts-orig-01"],
            _frequencyTool.Count(session, longest.A.Text, FrequencyMatchMode.NormalizedIdentifier).MatchedSubmissionIds);
    }

    [Fact]
    public void Pipeline_PythonTwoSum_ConnectsAllTools()
    {
        var root = ClassFrequencyToolTests.FindRepoRoot();
        var submissions = ClassFrequencyToolTests.LoadSubmissions(Path.Combine(root, "datasets", "week-03", "python"), "two-sum-*.py");
        var session = new ScanSessionContext("w3-py-ts", "1-two-sum", SourceLanguage.Python, null, submissions);
        var template = TemplateCodeTool.Read(session, root);
        Assert.NotNull(template);
        session = session with { TemplateCode = template };

        var orig = submissions.Single(item => item.SubmissionId == "two-sum-04");
        var copy = submissions.Single(item => item.SubmissionId == "two-sum-06");
        var match = Assert.Single(new WinnowingDetector().Detect(session.Language, session.TemplateCode ?? "", [orig, copy]));

        var snippets = SimilarSnippetTool.Read(orig, copy, match);
        Assert.NotEmpty(snippets);
        Assert.All(snippets, pair =>
        {
            Assert.Equal(pair.A.Text, pair.B.Text);
            Assert.Equal(pair.A.Range.FromLine + 2, pair.B.Range.FromLine);
        });

        var longest = snippets.OrderByDescending(pair => pair.A.Text.Length).First();
        Assert.Equal(["two-sum-04", "two-sum-06"], _frequencyTool.Count(session, longest.A.Text).MatchedSubmissionIds);
    }

    [Fact]
    public void Pipeline_CppCountPrimes_WorksWithoutTemplate()
    {
        var root = ClassFrequencyToolTests.FindRepoRoot();
        var submissions = ClassFrequencyToolTests.LoadSubmissions(Path.Combine(root, "datasets", "week-03", "cpp"), "cp-*.cpp");
        var session = new ScanSessionContext("w3-cpp-cp", "204-count-primes", SourceLanguage.Cpp, null, submissions);
        Assert.Null(TemplateCodeTool.Read(session, root));

        var orig = submissions.Single(item => item.SubmissionId == "cp-orig-11");
        var copy = submissions.Single(item => item.SubmissionId == "cp-copy-13-level-1");
        var match = Assert.Single(new WinnowingDetector().Detect(session.Language, "", [orig, copy]));

        var longest = SimilarSnippetTool.Read(orig, copy, match)
            .OrderByDescending(pair => pair.A.Text.Length)
            .First();

        Assert.Equal(["cp-copy-13-level-1", "cp-orig-11"], _frequencyTool.Count(session, longest.A.Text).MatchedSubmissionIds);
        Assert.Equal(
            ["cp-copy-13-level-1", "cp-copy-14-level-2", "cp-orig-11"],
            _frequencyTool.Count(session, longest.A.Text, FrequencyMatchMode.NormalizedIdentifier).MatchedSubmissionIds);
    }
}
