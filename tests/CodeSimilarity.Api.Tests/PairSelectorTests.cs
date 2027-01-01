using CodeSimilarity.Api.Services;
using CodeSimilarity.CodeTokenizer;
using CodeSimilarity.Matching;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;

namespace CodeSimilarity.Api.Tests;

public class PairSelectorTests
{
    [Fact]
    public void Gray_OnlyChanceOutranksClusterWithoutChangingOrientation()
    {
        var rare = Pair("z", "a", .50);
        PairOutcome[] pairs = [Pair("a", "b", .84), Pair("a", "c", .78), Pair("c", "b", .76),
            rare, Pair("a", "z", .50)];
        var options = new PairSelectionOptions { MaxPairs = 1, MaxTier1Pairs = 1 };
        Assert.Same(rare, Assert.Single(PairSelector.Select(pairs, [], options, _ => false)));
        options.MinSimilarity = 0;
        Assert.Same(pairs[0], Assert.Single(PairSelector.Select(pairs, [], options, _ => false)));
    }

    [Theory]
    [InlineData(.85, true)]
    [InlineData(.40, false)]
    public void Gray_OnlyReplaceIndependentlyCoveredPairs(double score, bool replace)
    {
        var pairs = Enumerable.Range(0, 10).Select(i => Pair($"p{i}", "hub", .8 - i * .01)).ToList();
        var extra = Pair("outside", "other", .60);
        pairs.AddRange([extra, Pair("hub", "h", .9), Pair("p9", "h", score)]);
        var options = new PairSelectionOptions { MaxPairs = 10, MaxTier1Pairs = 10 };
        var selected = PairSelector.Select(pairs, [], options, _ => false);
        Assert.Equal(10, selected.Count);
        Assert.Equal(replace, selected.Contains(extra));
        if (replace) Assert.DoesNotContain(pairs[9], selected);
    }

    [Theory]
    [InlineData(.50, "z")]
    [InlineData(.499, "y")]
    public void Structural_RequiresMutualEvidenceToChangeSource(double edge, string expected)
    {
        var files = Files();
        files["w"] = files["y"];
        PairOutcome[] pairs = [Pair("x", "y", .35), Pair("x", "z", .20), Pair("x", "w", .18),
            Pair("y", "z", .7), Pair("w", "y", edge), Pair("z", "w", .8)];
        var options = new PairSelectionOptions { MaxTier1Pairs = 0, MaxPairs = 1, UseSpareSlots = false };
        Assert.Equal(expected, Assert.Single(PairSelector.Select(pairs, [], options, tokens: files)).NameB);
    }

    [Fact]
    public void Gray_CancellationStopsBeforeRanking()
    {
        Assert.Throws<OperationCanceledException>(() => PairSelector.Select(
            [Pair("a", "b", .7)], [], new(), _ => false, ct: new CancellationToken(true)));
    }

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

    private static string Variant => Padding + Source.Replace("total", "sum1").Replace("item", "n").Replace("values", "data")
        + "print(sum1, 10, 20, 30, 40, 50, 60, 70, 80, 90)\n";

    [Fact]
    public async Task Pipeline_L4PreservesK8AndUsesTheOriginalOrder()
    {
        InputFile[] files = [new("changed", Variant), new("source", Source)];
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Pipeline_UnrelatedFlaggedFileDoesNotExcludeAnotherVariantsSource(bool comments)
    {
        var variant = comments ? Variant.Replace("\n", " # note\n") : Variant;
        const string other = "q = 9\nq = q + 4\nr = 5\nr = r / 3\ndef compute(values):\n"
            + "    item = len(values)\n    total = values[item-1]\n    return total\n";
        InputFile[] files = [new("x", variant), new("y", Source), new("z", other)];
        var output = await AnalysisPipeline.RunAsync(files, null, "python");
        Assert.Contains(output.AiCandidates, p => p.NameA == "x" && p.NameB == "y");
    }

    [Fact]
    public void SpareSlots_RestoreOnlyMissingSourcesAfterPrimaryPairsWithoutRepeatingK6()
    {
        var files = Files();
        files["z"] = Tokenizer.Tokenize(Padding + Source, "python");
        var source = Pair("x", "y", .28);
        var gray = Pair("a", "b", .64);
        Assert.Equal([gray, source], PairSelector.Select([source, gray], [], new(), tokens: files));
        Assert.Empty(PairSelector.Select([source], [], new() { UseSpareSlots = false }, tokens: files));
        Assert.Equal([gray], PairSelector.Select([source, gray], [], new() { MaxPairs = 1 }, tokens: files));
        Assert.Equal([source], PairSelector.Select([source], [], new(), _ => true, files));

        files["w"] = Tokenizer.Tokenize(Source.Replace("total", "count").Replace("item", "elem"), "python");
        var primary = Pair("x", "w", .15);
        Assert.Equal([primary], PairSelector.Select([source, primary], [], new(), tokens: files));
    }

    [Theory]
    [InlineData("python", "", " # note", "def helper(x):\n    return x * x + 777\n")]
    [InlineData("cpp", ";", " // note", "int helper(int x) { return x * x + 777; }\n")]
    public async Task Pipeline_K6IgnoresCommentsButStopsAtTemplates(string language, string end,
        string comment, string template)
    {
        string Lines(int start, string suffix, string gap) => string.Concat(Enumerable.Range(start, 80)
            .Select((i, j) => (j > 0 && j % 6 == 0 ? gap : "") + $"value += {i}{end}{suffix}\n"));
        Task<PipelineOutput> Run(string suffix, string gap) => AnalysisPipeline.RunAsync(
            [new("x", Lines(0, "", gap)), new("y", Lines(30, suffix, gap))],
            gap == "" ? null : string.Concat(Enumerable.Repeat(gap, 13)), language);

        var plain = await Run("", "");
        var commented = await Run(comment, "");
        var masked = await Run(comment, template);
        var score = Assert.Single(plain.Pairs).Result.Jaccard;
        Assert.True(score < .5);
        Assert.Equal(score, Assert.Single(commented.Pairs).Result.Jaccard);
        Assert.Equal(score, Assert.Single(masked.Pairs).Result.Jaccard);
        Assert.Single(plain.AiCandidates);
        Assert.Single(commented.AiCandidates);
        Assert.Empty(masked.AiCandidates);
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
            selection: new() { MinSimilarity = 80, K6Containment = 1, UseSpareSlots = false });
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
        Assert.Equal(expected, PairSelector.Select([pair], [], new() { UseSpareSlots = false }, tokens: files).Count == 1);
        Assert.Empty(PairSelector.Select([pair], [new(IdenticalKind.Exact, ["x", "y"])], new(), _ => true, files));
        files["y"] = files["y"].Take(24).ToArray();
        Assert.Empty(PairSelector.Select([pair], [], new(), tokens: files));
    }

    [Fact]
    public void Tier2_HigherContainmentCanOutrankTheOriginalSource()
    {
        var files = Files();
        var original = Pair("x", "y", .20, .24);
        var alternative = Pair("z", "x", .16, .42);
        var options = new PairSelectionOptions { MaxPairs = 1, UseSpareSlots = false };
        Assert.Equal([original], PairSelector.Select([original], [], options, tokens: files));
        Assert.Equal([alternative], PairSelector.Select([original, alternative], [], options, tokens: files));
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
        var options = new PairSelectionOptions { MaxTier1Pairs = first, MaxTier2Pairs = second, MaxPairs = cap, UseSpareSlots = false };
        var high = Enumerable.Range(0, 100).Select(i => Pair($"h{i}", "b", .5)).ToList();
        var low = Enumerable.Range(0, 100).Select(i => Pair($"l{i}", "b", .09)).ToList();
        var picked = PairSelector.Select(high.Concat(low), [], options, _ => true);
        Assert.Equal(gray, picked.Count(p => p.Result.Jaccard == .5));
        Assert.Equal(extra, picked.Count(p => p.Result.Jaccard < .5));
        Assert.Equal(gray, PairSelector.Select(high, [], options, _ => true).Count);
        Assert.Equal(cap == 0 ? 0 : second, PairSelector.Select(low, [], options, _ => true).Count);
    }

    [Fact]
    public void SpareSlots_PreserveBothTiersAndTakeRemainingGrayPairsFirst()
    {
        var top = Pair("a", "b", .82);
        var next = Pair("b", "c", .72);
        var low = Pair("c", "d", .25);
        var options = new PairSelectionOptions { MaxPairs = 3, MaxTier1Pairs = 1, MaxTier2Pairs = 2 };
        var picked = PairSelector.Select([next, top, low, Pair("d", "c", .25), Pair("a", "e", .85)],
            [], options, _ => true);
        Assert.Equal([top, low, next], picked);
    }

    [Fact]
    public void SpareSlots_UseRemainingTier2WithoutRescanningPairs()
    {
        var pairs = Enumerable.Range(0, 1000).Select(i => Pair($"a{i}", "b", .2)).ToList();
        var calls = 0;
        var picked = PairSelector.Select(pairs, [], new(), _ => { calls++; return true; });
        Assert.Equal(30, picked.Count);
        Assert.Equal(30, calls);
    }

    [Theory]
    [InlineData(.09999, false)]
    [InlineData(.10, true)]
    [InlineData(.11774, true)]
    public void SpareSlots_L4RequiresEvidenceAndNeverReplacesPrimary(double j, bool expected)
    {
        var pair = Pair("x", "y", j);
        var primary = Pair("a", "b", .21);
        PairOutcome[] pairs = [pair, primary];
        var selected = PairSelector.Select(pairs, [], new(), p => p == primary, Files());
        Assert.Equal(primary, selected[0]);
        Assert.Equal(expected, selected.Contains(pair));
        Assert.Equal([primary], PairSelector.Select(pairs, [], new() { MaxPairs = 1 }, p => p == primary, Files()));
        Assert.Empty(PairSelector.Select([pair], [], new(), tokens: Files("")));
    }

    [Fact]
    public void Select_NullCallbackKeepsTopGrayPairs()
    {
        var pairs = Enumerable.Range(50, 30).Select(i => Pair($"a{i}", "b", i / 100d)).ToList();
        Assert.Equal(pairs.AsEnumerable().Reverse().Take(3),
            PairSelector.Select(pairs, [], new() { MaxPairs = 3 }, null));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 3)]
    public void SpareSlots_CheckNearCoverageOnlyUntilFull(int cap, int checks)
    {
        var rejected = Pair("a", "b", .44);
        var near = Pair("a", "c", .43);
        var last = Pair("a", "d", .42);
        var main = Pair("a", "e", .15);
        var verified = new List<PairOutcome>();
        var picked = PairSelector.SelectWithContainment([rejected, near, last, main], [],
            new() { MaxPairs = cap }, p => p == main ? .65 : .61, p =>
            {
                verified.Add(p);
                return p != rejected;
            });
        Assert.Equal(new[] { main, near }.Take(cap), picked);
        Assert.Equal(new[] { main, rejected, near }.Take(checks), verified);
    }

    [Fact]
    public void SpareSlots_PreferNewFilesAfterBothPrimaryAndNearThresholdPairs()
    {
        var files = Files();
        files["w"] = files["z"];
        var primary = Pair("x", "y", .35, .8);
        var covered = Pair("x", "z", .33, .7);
        var unseen = Pair("x", "w", .25, .5);
        var gray = Pair("z", "t", .7);
        var near = Pair("r", "s", .15);
        var selected = PairSelector.SelectWithContainment([unseen, covered, near, primary, gray], [],
            new() { MaxPairs = 5 }, p => p == near ? .63 : null, _ => true, files);
        Assert.Equal([gray, primary, near, unseen], selected);
    }

    [Fact]
    public void SpareSlots_K6PreservesPrimaryThenSelectsOnlyVerifiedNearMatches()
    {
        var low = Pair("a", "b", .44);
        var near = Pair("a", "c", .43);
        var weak = Pair("b", "c", .42);
        var main = Pair("d", "e", .09);
        var calls = new HashSet<PairOutcome>();
        var actual = PairSelector.SelectWithContainment([low, near, weak, main, Pair("c", "a", .43)], [], new(), p =>
        {
            Assert.True(calls.Add(p));
            if (p == low) return null;
            if (p == near) return .60;
            return p == weak ? .599 : .65;
        }, _ => true);
        Assert.Equal([main, near], actual);
        Assert.Equal(4, calls.Count);
    }

    [Fact]
    public void SpareSlots_RespectDisabledTiersAndSkipK6AtFullCapacity()
    {
        var gray = Pair("a", "b", .61);
        var low = Pair("x", "y", .14);
        var files = Files();
        Assert.Equal([gray], PairSelector.Select([gray, low], [], new() { MaxTier2Pairs = 0 }, _ => true, files));
        Assert.Equal([low], PairSelector.Select([gray, low], [], new() { MaxTier1Pairs = 0 }, _ => true, files));
        Assert.Equal([gray, low], PairSelector.Select([gray, low, Pair("a", "c", .25)], [],
            new() { MaxPairs = 2, MaxTier1Pairs = 1, MaxTier2Pairs = 1 },
            isContained: _ => throw new InvalidOperationException(), tokens: files));
    }

    [Fact]
    public void SpareSlots_NearL4AlsoPassingK6_IsSelectedOnlyOnce()
    {
        var pair = Pair("x", "y", .11);
        var selected = PairSelector.SelectWithContainment([pair, Pair("y", "x", .11)], [], new(), _ => .70, _ => true, Files());
        Assert.Equal([pair], selected);
    }

    [Theory]
    [InlineData(30, 80, 30, 80)]
    [InlineData(100, 20, 100, 20)]
    [InlineData(130, 0, 120, 0)]
    [InlineData(90, 80, 70, 50)]
    [InlineData(0, 0, 0, 0)]
    public void SpareSlots_KeepFixedSelectionAsPrefix(int high, int low, int expectedGray, int expectedExtra)
    {
        var options = new PairSelectionOptions { MaxTier1Pairs = 70, MaxTier2Pairs = 50, MaxPairs = 120 };
        var pairs = Enumerable.Range(0, high).Select(i => Pair($"h{i}", "b", .5))
            .Concat(Enumerable.Range(0, low).Select(i => Pair($"l{i}", "b", .22))).ToList();
        var selected = PairSelector.Select(pairs, [], options, _ => true);
        options.UseSpareSlots = false;
        var original = PairSelector.Select(pairs, [], options, _ => true);
        Assert.Equal(original, selected.Take(original.Count));
        Assert.Equal(expectedGray, selected.Count(p => p.Result.Jaccard >= .5));
        Assert.Equal(expectedExtra, selected.Count(p => p.Result.Jaccard < .5));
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
