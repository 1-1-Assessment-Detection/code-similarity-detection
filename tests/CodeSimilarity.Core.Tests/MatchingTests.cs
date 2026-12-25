using CodeSimilarity.CodeTokenizer;
using CodeSimilarity.Matching;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;
using static CodeSimilarity.Core.Tests.TestTokens;

namespace CodeSimilarity.Core.Tests;

/// <summary>M01: bài trống.</summary>
public class EmptySubmissionCheckerTests
{
    [Theory]
    [InlineData("", "python", true)]
    [InlineData("   \r\n ", "cpp", true)]
    [InlineData("# c", "python", true)]
    [InlineData("// c\n/* d */", "cpp", true)]
    [InlineData("x", "python", false)]
    [InlineData(";", "cpp", false)]
    public void IsEmpty(string code, string language, bool expected)
    {
        Assert.Equal(expected, EmptySubmissionChecker.IsEmpty(code, language));
    }

    [Fact]
    public void Split_PutsEveryIdInExactlyOneGroup()
    {
        var result = EmptySubmissionChecker.Split(new Dictionary<string, string>
        {
            ["blank"] = "   ", ["comment"] = "# x", ["short"] = "a = 1", ["masked"] = "\n\n",
        }, "python");

        Assert.Equal(["blank", "comment", "masked"], result.Empty.Order());
        Assert.Equal("a = 1", Assert.Single(result.Valid).Value);
    }
}

/// <summary>M02: tìm vùng template.</summary>
public class TokenMatcherTests
{
    [Fact]
    public void EmptyTemplate_NoRegions()
    {
        var sub = Of("a", "b");
        Assert.Empty(TokenMatcher.FindTemplateRegions([], sub));
        Assert.Equal([false, false], TokenMatcher.MarkTemplateRegion([], sub));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void TemplateShorterThanMinChunk_MustMatchInFull(int length)
    {
        var template = Of(Seq("t", length));
        var sub = Of([.. Seq("x", 3), .. Seq("t", length), .. Seq("y", 2)]);

        var region = Assert.Single(TokenMatcher.FindTemplateRegions(template, sub));

        Assert.Equal((3, 3 + length - 1), (region.StartTokenIndex, region.EndTokenIndex));
        Assert.Equal((4, 0), (region.StartLine, region.StartColumn));
        Assert.Equal(3 + length, region.EndLine);
    }

    [Theory]
    [InlineData(7, false)]
    [InlineData(8, true)]
    public void SecondChunk_IsKeptOnlyFromEightTokens(int secondLength, bool kept)
    {
        // Đoạn đầu 20 token (đã đủ 70%), đoạn sau 7 hoặc 8 token, giữa hai đoạn có code chèn thêm
        var head = Seq("h", 20);
        var tail = Seq("t", secondLength);
        var template = Of([.. head, .. tail]);
        var sub = Of([.. head, .. Seq("mid", 4), .. tail]);

        var regions = TokenMatcher.FindTemplateRegions(template, sub);

        Assert.Equal(kept ? 2 : 1, regions.Count);
    }

    [Theory]
    [InlineData(13, false)]
    [InlineData(14, true)]
    [InlineData(15, true)]
    public void CoverageThreshold_Is70Percent(int matched, bool found)
    {
        var template = Of(Seq("t", 20));
        var sub = Of([.. Seq("t", 20).Take(matched), .. Seq("x", 5)]);

        Assert.Equal(found, TokenMatcher.FindTemplateRegions(template, sub).Count == 1);
    }

    [Fact]
    public void ChunksMustFollowTemplateOrder()
    {
        var a = Seq("a", 10);
        var b = Seq("b", 8);
        var template = Of([.. a, .. b]);

        // Đảo thứ tự: chỉ đoạn dài (10/18 = 55%) giữ được thứ tự -> không đủ 70%
        Assert.Empty(TokenMatcher.FindTemplateRegions(template, Of([.. b, .. a])));
        Assert.Equal(2, TokenMatcher.FindTemplateRegions(template, Of([.. a, "x", .. b])).Count);
    }

    [Fact]
    public void RenamedIdentifiers_DoNotMatch_BecauseTextMustBeEqual()
    {
        var template = Tokenizer.Tokenize("def solve(nums):\n    pass", "python");
        var renamed = Tokenizer.Tokenize("def other(arr):\n    pass", "python");

        Assert.Empty(TokenMatcher.FindTemplateRegions(template, renamed));
    }

    [Fact]
    public void Mark_HasSubmissionLength_AndIncludesLastTokenOfRegion()
    {
        var template = Of(Seq("t", 8));
        var sub = Of(["x", .. Seq("t", 8), "y"]);

        Assert.Equal([false, true, true, true, true, true, true, true, true, false],
            TokenMatcher.MarkTemplateRegion(template, sub));
    }
}

/// <summary>M03: nhóm trùng 100%.</summary>
public class IdenticalGroupFinderTests
{
    private static Dictionary<string, IReadOnlyList<Token>> Map(params (string Id, List<Token> Tokens)[] items) =>
        items.ToDictionary(i => i.Id, i => (IReadOnlyList<Token>)i.Tokens);

    [Theory]
    [InlineData(19, false)]
    [InlineData(20, true)]
    [InlineData(21, true)]
    public void MinTokens(int length, bool grouped)
    {
        var groups = IdenticalGroupFinder.Find(Map(("a", Of(Seq("t", length))), ("b", Of(Seq("t", length)))));

        Assert.Equal(grouped ? 1 : 0, groups.Count);
    }

    [Fact]
    public void DistinguishesExactAndRenamed_AndExcludesDifferentLiterals()
    {
        static List<Token> Py(string name, int literal) => Tokenizer.Tokenize(
            $"def f({name}):\n    total = 0\n    for i in range({name}):\n        total += i * {literal}\n    return total", "python");
        static List<Token> Other() => Tokenizer.Tokenize(
            "class Node:\n    def __init__(self, value=None, left=None, right=None):\n        self.value = value", "python");

        var exact = Assert.Single(IdenticalGroupFinder.Find(Map(("a", Py("n", 2)), ("b", Py("n", 2)), ("x", Py("n", 3)), ("y", Other()))));
        Assert.Equal(IdenticalKind.Exact, exact.Kind);
        Assert.Equal(["a", "b"], exact.SubmissionIds);

        var renamed = Assert.Single(IdenticalGroupFinder.Find(Map(("a", Py("n", 2)), ("b", Py("n", 2)), ("c", Py("m", 2)))));
        Assert.Equal(IdenticalKind.RenamedOnly, renamed.Kind);
        Assert.Equal(["a", "b", "c"], renamed.SubmissionIds);
    }
}

/// <summary>M04: dấu vân tay.</summary>
public class WinnowingFingerprintTests
{
    [Theory]
    [InlineData(5, 4, 0)]
    [InlineData(5, 5, 1)]
    [InlineData(5, 8, 1)]   // K + W - 1: đúng một cửa sổ
    [InlineData(8, 7, 0)]
    [InlineData(8, 8, 1)]
    [InlineData(8, 11, 1)]
    public void Count_AtBoundaries(int k, int tokens, int expected)
    {
        Assert.Equal(expected, WinnowingMatcher.GetFingerprints(Of(Seq("t", tokens)), k, 4).Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveK_HasNoFingerprint(int k)
    {
        Assert.Empty(WinnowingMatcher.GetFingerprints(Of(Seq("t", 10)), k));
        Assert.Equal(0, WinnowingMatcher.Compare(Of("a"), Of("a"), k).SharedCount);
    }

    [Fact]
    public void Ties_TakeRightmostPosition_WithoutRepeats()
    {
        var tokens = Of(Enumerable.Repeat("a", 10).ToArray()); // 6 cụm giống nhau, 3 cửa sổ

        var fingerprints = WinnowingMatcher.GetFingerprints(tokens, k: 5, w: 4);

        Assert.Equal([3, 4, 5], fingerprints.Select(f => f.TokenIndex));
    }

    [Fact]
    public void SameInput_GivesSameResult()
    {
        var tokens = Of(Seq("t", 40));
        Assert.Equal(WinnowingMatcher.GetFingerprints(tokens, 8, 4), WinnowingMatcher.GetFingerprints(tokens, 8, 4));
    }
}

/// <summary>M05: so sánh.</summary>
public class WinnowingCompareTests
{
    [Fact]
    public void HandComputedExample_AndSwappedOrder()
    {
        var a = Of("1", "2");
        var b = Of("2", "3", "4");

        var ab = WinnowingMatcher.Compare(a, b, k: 1, w: 1);
        var ba = WinnowingMatcher.Compare(b, a, k: 1, w: 1);

        Assert.Equal(1, ab.SharedCount);
        Assert.Equal(0.25, ab.Jaccard);
        Assert.Equal(0.5, ab.ContainmentA);
        Assert.Equal(1.0 / 3, ab.ContainmentB);
        Assert.Equal([new CodeSpan(2, 0, 2, 1)], ab.SpansA);
        Assert.Equal([new CodeSpan(1, 0, 1, 1)], ab.SpansB);
        Assert.Equal((ab.Jaccard, ab.ContainmentB, ab.ContainmentA), (ba.Jaccard, ba.ContainmentA, ba.ContainmentB));
        Assert.Equal(ab.SpansA, ba.SpansB);
        Assert.Equal(ab.SpansB, ba.SpansA);
    }

    [Fact]
    public void EmptyInputs_GiveZero()
    {
        var result = WinnowingMatcher.Compare([], [], 1, 1);

        Assert.Equal((0d, 0d, 0d, 0), (result.Jaccard, result.ContainmentA, result.ContainmentB, result.SharedCount));
        Assert.Empty(result.SpansA);
    }

    [Fact]
    public void Identical_IsFullMatch_WithOneMergedSpan()
    {
        var tokens = Of(Seq("t", 20));

        var result = WinnowingMatcher.Compare(tokens, tokens, 5, 4);

        Assert.Equal((1d, 1d, 1d), (result.Jaccard, result.ContainmentA, result.ContainmentB));
        Assert.Equal([new CodeSpan(1, 0, 20, 3)], result.SpansA);
    }

    [Fact]
    public void SeparatedMatches_AreNotMergedAcrossUnmatchedTokens()
    {
        var a = Of("p", "q", "XX", "r", "s");
        var b = Of("p", "q", "YY", "r", "s");

        var result = WinnowingMatcher.Compare(a, b, k: 2, w: 1);

        Assert.Equal([new CodeSpan(1, 0, 2, 1), new CodeSpan(4, 0, 5, 1)], result.SpansA);
    }

    [Fact]
    public void Prepare_GivesSameResultAsDirectCompare()
    {
        var a = Of([.. Seq("s", 15), .. Seq("a", 10)]);
        var b = Of([.. Seq("b", 10), .. Seq("s", 15)]);

        var direct = WinnowingMatcher.Compare(a, b, 8, 4);
        var prepared = WinnowingMatcher.Compare(WinnowingMatcher.Prepare(a, 8, 4), WinnowingMatcher.Prepare(b, 8, 4));

        Assert.Equal((direct.Jaccard, direct.SharedCount), (prepared.Jaccard, prepared.SharedCount));
        Assert.Equal(direct.SpansA, prepared.SpansA);
        Assert.Equal(direct.SpansB, prepared.SpansB);
    }
}

/// <summary>M06: đoạn trùng.</summary>
public class DuplicateSegmentFinderTests
{
    [Theory]
    [InlineData(7, 0)]
    [InlineData(8, 1)]
    [InlineData(9, 1)]
    public void MinimumLength(int length, int expected)
    {
        var a = Of([.. Seq("t", length), "x"]);
        var b = Of([.. Seq("t", length), "y"]);

        Assert.Equal(expected, DuplicateSegmentFinder.Find(a, b).Count);
    }

    [Fact]
    public void RenamedIdentifiers_StillMatch()
    {
        var a = Tokenizer.Tokenize("def f(n):\n    return n * n + 1", "python");
        var b = Tokenizer.Tokenize("def g(m):\n    return m * m + 1", "python");

        var segment = Assert.Single(DuplicateSegmentFinder.Find(a, b));

        Assert.Equal(a.Count, segment.TokenCount);
        Assert.Equal(new CodeSpan(1, 0, 2, 20), segment.A);
        Assert.Equal(new CodeSpan(1, 0, 2, 20), segment.B);
    }

    [Fact]
    public void SwappedBlocks_AreBothFound_OrderedByA()
    {
        var x = Seq("x", 9);
        var y = Seq("y", 12);

        var segments = DuplicateSegmentFinder.Find(Of([.. x, .. y]), Of([.. y, .. x]));

        Assert.Equal([9, 12], segments.Select(s => s.TokenCount));
        Assert.Equal(new CodeSpan(1, 0, 9, 2), segments[0].A);
        Assert.Equal(new CodeSpan(13, 0, 21, 2), segments[0].B);
    }

    [Fact]
    public void EachTokenIsUsedOnce_WhenBlockRepeats()
    {
        var x = Seq("x", 8);

        var segment = Assert.Single(DuplicateSegmentFinder.Find(Of(x), Of([.. x, .. x])));

        Assert.Equal(8, segment.TokenCount);
    }

    [Fact]
    public void OverlappingCandidates_TakeLongestFirst()
    {
        var x = Seq("x", 16);

        // B chứa x[0..10] rồi x[6..16]: đoạn dài nhất dùng trước, phần còn lại của A chỉ còn 6 token (< 8)
        var segment = Assert.Single(DuplicateSegmentFinder.Find(Of(x), Of([.. x[..10], "sep", .. x[6..]])));

        Assert.Equal(10, segment.TokenCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveMinTokens_IsRejected(int minTokens)
    {
        Assert.Throws<ArgumentOutOfRangeException>("minTokens",
            () => DuplicateSegmentFinder.Find(Of("a"), Of("a"), minTokens));
    }

    [Fact]
    public void SingleTokenMatch_IsAllowedWithMinimumOfOne()
    {
        var segment = Assert.Single(DuplicateSegmentFinder.Find(Of("a"), Of("a"), 1));
        Assert.Equal(1, segment.TokenCount);
    }
}
