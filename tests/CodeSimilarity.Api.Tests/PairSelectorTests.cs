using CodeSimilarity.Api.Services;
using CodeSimilarity.CodeTokenizer;
using CodeSimilarity.Matching;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;

namespace CodeSimilarity.Api.Tests;

public class PairSelectorTests
{
    private static PairOutcome Pair(string a, string b, double j, double containment = 0) =>
        new(a, b, new WinnowingResult(j, containment, 0, 1, [], []));

    private const string Source = "def compute(values):\n    total = 0\n    for item in values:\n        total += item * item\n    return total + len(values)\n";
    private const string Padding = "a = 7\na = a * 2\nb = 4\nb = b - 1\n";

    private static Dictionary<string, IReadOnlyList<Token>> Files(string padding = Padding) => new()
    {
        ["x"] = Tokenizer.Tokenize(padding + Source.Replace("total", "sum1").Replace("item", "n").Replace("values", "data"), "python"),
        ["y"] = Tokenizer.Tokenize(Source, "python"),
        ["z"] = Tokenizer.Tokenize(Source.Replace("item", "value"), "python")
    };

    [Fact]
    public async Task Pipeline_L4PreservesK8AndUsesTheOriginalOrder()
    {
        var variant = Padding + Source.Replace("total", "sum1").Replace("item", "n").Replace("values", "data")
            + "print(sum1, 10, 20, 30, 40, 50, 60, 70, 80, 90)\n";
        InputFile[] files = [new("changed", variant), new("source", Source)];
        var output = await AnalysisPipeline.RunAsync(files, null, "python");
        var pair = Assert.Single(output.Pairs);
        Assert.InRange(pair.Result.Jaccard, .12, .49999);
        var request = Assert.Single(output.AiCandidates);
        Assert.Equal(("changed", "source"), (request.NameA, request.NameB));
        Assert.Equal(Math.Round(pair.Result.Jaccard * 100, 2), request.Similarity);
        var disabled = await AnalysisPipeline.RunAsync(files, null, "python",
            selection: new() { MaxTier2Pairs = 0 });
        Assert.Empty(disabled.AiCandidates);
        var original = Assert.Single(disabled.Pairs).Result;
        Assert.Equal(original.Jaccard, pair.Result.Jaccard);
        Assert.Equal(original.SpansA, pair.Result.SpansA);
        Assert.Equal(original.SpansB, pair.Result.SpansB);
    }

    [Fact]
    public async Task Pipeline_K6ChecksCoverageWithoutPadding()
    {
        static string Lines(int start) => string.Concat(Enumerable.Range(start, 80).Select(i => $"value += {i}\n"));
        InputFile[] files = [new("a", Lines(0)), new("b", Lines(20))];
        var output = await AnalysisPipeline.RunAsync(files, null, "python",
            selection: new() { MinSimilarity = 80 });
        Assert.Equal(.65, new PairSelectionOptions().K6Containment);
        Assert.Single(output.AiCandidates);
        var strict = await AnalysisPipeline.RunAsync(files, null, "python",
            selection: new() { MinSimilarity = 80, K6Containment = 1 });
        Assert.Empty(strict.AiCandidates);
    }

    [Fact]
    public void Tier2_RanksSourcesBeforeK6_ExcludesReverseDuplicates()
    {
        var best = Pair("y", "x", .14, .8);
        var backup = Pair("y", "z", .4);
        var selected = PairSelector.Select([backup, Pair("x", "z", .3, .2), best, Pair("x", "y", .14, .8)],
            [], new() { MaxTier2Pairs = 2 }, p => p == backup || p == best, Files());
        Assert.Equal([best, backup], selected);
    }

    [Theory]
    [InlineData(.1199, false)]
    [InlineData(.12, true)]
    [InlineData(.14, true)]
    public void Tier2_UsesExactThresholdAndExcludesShortOrIdenticalFiles(double score, bool expected)
    {
        var files = Files();
        var pair = Pair("x", "y", score);
        Assert.Equal(expected, PairSelector.Select([pair], [], new(), tokens: files).Count == 1);
        Assert.Empty(PairSelector.Select([pair], [new(IdenticalKind.Exact, ["x", "y"])], new(), _ => true, files));
        files["y"] = files["y"].Take(24).ToArray();
        Assert.Empty(PairSelector.Select([pair], [], new(), tokens: files));
    }

    [Fact]
    public void UsedVariablesAndRenamedSiblings_DoNotQualifyAsSources()
    {
        var pair = Pair("x", "y", .14);
        Assert.Empty(PairSelector.Select([pair], [], new(), tokens: Files(Padding + "print(a, b)\n")));
        var files = Files();
        files["y"] = files["x"].SkipWhile(t => t.Line <= 4).ToArray();
        Assert.Empty(PairSelector.Select([pair], [], new(), tokens: files));
    }

    [Theory]
    [InlineData(20, 10, 30, 20, 10)]
    [InlineData(70, 50, 120, 70, 50)]
    [InlineData(20, 10, 22, 20, 2)]
    [InlineData(20, 10, 0, 0, 0)]
    public void FixedQuotas_DoNotBorrowSlots(int first, int second, int cap, int gray, int extra)
    {
        var options = new PairSelectionOptions { MaxTier1Pairs = first, MaxTier2Pairs = second, MaxPairs = cap };
        var high = Enumerable.Range(0, 100).Select(i => Pair($"h{i}", "b", .5)).ToList();
        var low = Enumerable.Range(0, 100).Select(i => Pair($"l{i}", "b", .09)).ToList();
        var picked = PairSelector.Select(high.Concat(low), [], options, _ => true);
        Assert.Equal(gray, picked.Count(p => p.Result.Jaccard == .5));
        Assert.Equal(extra, picked.Count(p => p.Result.Jaccard < .5));
        Assert.Equal(gray, PairSelector.Select(high, [], options, _ => true).Count);
        Assert.Equal(cap == 0 ? 0 : second, PairSelector.Select(low, [], options, _ => true).Count);
    }

    [Fact]
    public void Cpp_RecognizesUnusedArithmeticWithoutDependingOnVariableNames()
    {
        var files = Files();
        files["x"] = Tokenizer.Tokenize("int q=4;\nq=q+2;\nint r=6;\nr=r*2;\nint f(int a){ return a*a; }", "cpp");
        files["y"] = Tokenizer.Tokenize("int count(int num){ int value=0; for(int i=0;i<num;i++){value+=i;} return value; }", "cpp");
        Assert.Single(PairSelector.Select([Pair("y", "x", .14)], [], new(), tokens: files));
    }
}
