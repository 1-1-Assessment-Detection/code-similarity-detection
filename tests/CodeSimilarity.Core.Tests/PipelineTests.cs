using System.Net;
using System.Text;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Services;
using CodeSimilarity.Matching;
using Tokenizer = CodeSimilarity.CodeTokenizer.CodeTokenizer;

namespace CodeSimilarity.Core.Tests;

internal static class Sources
{
    public const string Sum =
        "def total(values):\n    result = 0\n    for v in values:\n        if v > 0:\n            result += v\n    return result\n";

    /// <summary>Sum đổi hết tên.</summary>
    public const string SumRenamed =
        "def acc(items):\n    s = 0\n    for x in items:\n        if x > 0:\n            s += x\n    return s\n";

    public const string Unrelated =
        "class Node:\n    pass\n\nimport os\nprint(os.getcwd())\n";

    public const string CppSum =
        "int total(int* v, int n) {\n  int r = 0;\n  for (int i = 0; i < n; i++) {\n    if (v[i] > 0) r += v[i];\n  }\n  return r;\n}\n";

    /// <summary>Template dài hơn 8 token, không xuất hiện trong các bài trên.</summary>
    public const string ForeignTemplate = "import heapq\nfrom collections import deque, Counter, defaultdict\n";
}

/// <summary>P01: luồng so khớp.</summary>
public class AnalysisPipelineTests
{
    [Fact]
    public async Task RenamedBodies_AfterSameTemplate_AreGroupedWithoutTemplateLines()
    {
        const string template = "import heapq\nfrom collections import deque, Counter, defaultdict\n";
        var output = await AnalysisPipeline.RunAsync(
            [new("a", template + Sources.Sum), new("b", template + Sources.SumRenamed)], template, "python");

        Assert.Empty(output.Warnings);
        Assert.Equal(IdenticalKind.RenamedOnly, Assert.Single(output.IdenticalGroups).Kind);
        var result = Assert.Single(output.Pairs).Result;
        Assert.Equal(1d, result.Jaccard);
        Assert.Equal(3, Assert.Single(result.SpansA).StartLine);
        Assert.Equal(3, Assert.Single(result.SpansB).StartLine);
        Assert.Empty(output.AiCandidates);
    }

    [Fact]
    public async Task SwappedFunctions_KeepScoreAndOriginalCoordinatesInBothOrders()
    {
        const string twice = "def double(x):\n    return x * 2 + 1";
        const string square = "def square(x):\n    y = x * x\n    return y - 4";
        var a = new InputFile("a", twice + "\n\n" + square);
        var b = new InputFile("b", square + "\n\n" + twice);
        var forward = Assert.Single((await AnalysisPipeline.RunAsync([a, b], null, "python")).Pairs);
        var reverse = Assert.Single((await AnalysisPipeline.RunAsync([b, a], null, "python")).Pairs);

        Assert.Equal(("a", "b"), (forward.NameA, forward.NameB));
        Assert.Equal(("b", "a"), (reverse.NameA, reverse.NameB));
        Assert.Equal(45.45, forward.Result.Jaccard * 100, 2);
        Assert.Equal(forward.Result.Jaccard, reverse.Result.Jaccard);
        Assert.Equal(forward.Result.SpansA, reverse.Result.SpansB);
        Assert.Equal(forward.Result.SpansB, reverse.Result.SpansA);

        // Mốc #56 trước khi cải tiến: double và square vẫn bị gộp ở cả hai bài.
        var spanA = Assert.Single(forward.Result.SpansA);
        var spanB = Assert.Single(forward.Result.SpansB);
        Assert.Equal((1, 6), (spanA.StartLine, spanA.EndLine));
        Assert.Equal((1, 6), (spanB.StartLine, spanB.EndLine));
    }

    [Theory]
    [InlineData("python", "# comment", 0)]
    [InlineData("python", "pass", 1)]
    [InlineData("python", "print(1)", 4)]
    [InlineData("python", "x = 1 + 2 + 3", 7)]
    [InlineData("python", "x = -1 + 2 + 3", 8)]
    [InlineData("python", "x = 1 + 2 + 3 + 4", 9)]
    [InlineData("cpp", "// comment", 0)]
    [InlineData("cpp", ";", 1)]
    [InlineData("cpp", "int *x;", 4)]
    [InlineData("cpp", "int x = 1 + 2;", 7)]
    [InlineData("cpp", "const int x = 1 + 2;", 8)]
    [InlineData("cpp", "int x = 1 + 2 + 3;", 9)]
    public async Task ShortIdenticalFiles_RequireAtLeastEightTokens(string language, string code, int count)
    {
        Assert.Equal(count, Tokenizer.Tokenize(code, language).Count);
        var output = await AnalysisPipeline.RunAsync([new("a", code), new("b", code)], null, language);
        Assert.Equal(count == 0 ? 2 : 0, output.Skipped.Count);
        var warnings = output.Warnings.Where(w => w.Contains("Winnowing"));
        if (count is > 0 and < 8)
            Assert.Equal(new[] { "a", "b" }.Select(name => $"{name}: chỉ có {count}/8 token, bỏ qua Winnowing."), warnings);
        else
            Assert.Empty(warnings);

        if (count >= 8)
            Assert.Equal(1d, Assert.Single(output.Pairs).Result.Jaccard);
        else
        {
            Assert.Empty(output.Pairs);
            Assert.Empty(output.IdenticalGroups);
            Assert.Empty(output.AiCandidates);
        }
    }

    [Theory]
    [InlineData("python", "import math\n", Sources.Sum, "print(1) # comment")]
    [InlineData("cpp", "using namespace std;\n", Sources.CppSum, "int *x; // comment")]
    public async Task ShortFileAfterCleaning_KeepsOtherScoresAndSpans(string language, string template, string code, string shortCode)
    {
        var a = new InputFile("a", template + code);
        var b = new InputFile("b", template + code);
        var baseline = await AnalysisPipeline.RunAsync([a, b], template, language);
        var output = await AnalysisPipeline.RunAsync([a, new("short", template + shortCode), b], template, language);

        Assert.Equal("short: chỉ có 4/8 token, bỏ qua Winnowing.", Assert.Single(output.Warnings));
        Assert.Empty(output.Skipped);
        var expected = Assert.Single(baseline.Pairs).Result;
        var pair = Assert.Single(output.Pairs);
        Assert.Equal(("a", "b"), (pair.NameA, pair.NameB));
        Assert.Equal(expected.Jaccard, pair.Result.Jaccard);
        Assert.Equal(expected.SpansA, pair.Result.SpansA);
        Assert.Equal(expected.SpansB, pair.Result.SpansB);
    }

    [Theory]
    [InlineData("python", Sources.Sum, "def broken(:\n    return (")]
    [InlineData("cpp", Sources.CppSum, "int broken( { return ;")]
    public async Task MalformedFile_DoesNotPreventComparingValidFiles(string language, string code, string broken)
    {
        var output = await AnalysisPipeline.RunAsync(
            [new("a", code), new("broken", broken), new("b", code)], null, language);

        var pair = Assert.Single(output.Pairs);
        Assert.Equal(("a", "b"), (pair.NameA, pair.NameB));
        Assert.Equal(1d, pair.Result.Jaccard);
    }

    [Fact]
    public async Task Bug07_ShortCppTemplate_LeavesInsertedStatementUnmasked()
    {
        const string template = "int f() { return 0; }";
        const string code = "int f() { int x; return 0; }";

        var scan = await AnalysisPipeline.RunAsync([new("a", code)], template, "cpp");
        var display = AnalysisPipeline.CleanForDisplay(code, template, "cpp");

        Assert.Equal("a: chỉ có 3/8 token, bỏ qua Winnowing.", Assert.Single(scan.Warnings));
        Assert.Empty(scan.Skipped);
        Assert.Empty(scan.AiTemplateRegions);
        Assert.Equal("          int x;            ", display);
    }

    [Theory]
    [InlineData("cpp", "int f() { return 0; }", "int f() { if (x) { return 0; } return 0; }", "if (x) { return 0; }")]
    [InlineData("cpp", "void f() {}", "void f() { int x; }", "int x;")]
    [InlineData("python", "def f(x):\n    pass", "def f(x):\n    return x + 1", "return x + 1")]
    [InlineData("python", "def f(x):\n    return 0", "def f(x):\n    if x:\n        return 0\n    return 0",
        "if x:\n        return 0")]
    public void ShortFunction_OnlyMasksTheMatchingFrame(string language, string template, string code, string kept)
    {
        Assert.Equal(kept, AnalysisPipeline.CleanForDisplay(code, template, language).Trim());
    }

    [Theory]
    [InlineData("int g() { return 0; }")]
    [InlineData("int f() { return 1; } int g() { return 0; }")]
    [InlineData("int f() { if (x) { return 0; } return 2; }")]
    [InlineData("int f() { int x; return 0; return 0; }")]
    [InlineData("int f() { int x; return 0; } int f() { int y; return 0; }")]
    [InlineData("int f() { int x; return 0;")]
    public async Task ShortFunction_UncertainMatch_LeavesSubmissionForFallback(string code)
    {
        const string template = "int f() { return 0; }";
        var scan = await AnalysisPipeline.RunAsync([new("a", code)], template, "cpp");

        Assert.Single(scan.Warnings);
        Assert.Equal(code, AnalysisPipeline.CleanForDisplay(code, template, "cpp"));
    }

    [Fact]
    public async Task NoFiles_AndSingleFile_HaveNoPairs()
    {
        var none = await AnalysisPipeline.RunAsync([], null, "python");
        var one = await AnalysisPipeline.RunAsync([new("a", Sources.Sum)], null, "python");

        Assert.Empty(none.Pairs);
        Assert.Empty(one.Pairs);
        Assert.Empty(one.Skipped);
        Assert.Contains("template", Assert.Single(one.Warnings));
    }

    [Theory]
    [InlineData("python", Sources.Sum, "# chú thích\n")]
    [InlineData("cpp", Sources.CppSum, "// chú thích\n")]
    public async Task Pairs_MatchDirectWinnowing_K8W4_AndIdenticalGroupIsFullScore(string language, string source, string comment)
    {
        var output = await AnalysisPipeline.RunAsync([new("a", source), new("b", comment + source)], null, language);

        Assert.Equal((8, 4), (AnalysisPipeline.K, AnalysisPipeline.W));
        var pair = Assert.Single(output.Pairs);
        var tokens = Tokenizer.Tokenize(source, language);
        Assert.Equal(WinnowingMatcher.Compare(tokens, tokens, 8, 4).SharedCount, pair.Result.SharedCount);
        Assert.Equal(1d, pair.Result.Jaccard);
        var group = Assert.Single(output.IdenticalGroups);
        Assert.Equal(IdenticalKind.Exact, group.Kind);
        Assert.Equal(["a", "b"], group.SubmissionIds);
    }

    [Fact]
    public async Task SkipsBlankAndUnrelatedPairs_NoSelfPairs_IndependentOfInputOrder()
    {
        InputFile[] files =
        [
            new("a", Sources.Sum), new("b", Sources.SumRenamed), new("c", Sources.Unrelated),
            new("blank", "# chỉ có comment\n"), new("blank2", "\n"),
        ];

        var forward = await AnalysisPipeline.RunAsync(files, null, "python");
        var backward = await AnalysisPipeline.RunAsync(files.Reverse().ToList(), null, "python");

        static string[] Keys(PipelineOutput o) => o.Pairs
            .Select(p => string.Join('|', new[] { p.NameA, p.NameB }.Order()) + ":" + p.Result.Jaccard)
            .Order().ToArray();
        Assert.Equal(["a|b:1"], Keys(forward));
        Assert.Equal(Keys(forward), Keys(backward));
        Assert.Equal(["blank", "blank2"], forward.Skipped.Select(s => s.Name).Order());
        Assert.DoesNotContain(forward.IdenticalGroups, g => g.SubmissionIds.Contains("blank"));
    }

    [Fact]
    public async Task TemplateOnlySubmission_IsSkipped()
    {
        const string template = "def total(values):\n    result = 0\n    return result\n";

        var output = await AnalysisPipeline.RunAsync([new("t", template), new("a", Sources.Sum)], template, "python");

        Assert.Equal("t", Assert.Single(output.Skipped).Name);
        Assert.DoesNotContain(output.Warnings, w => w.StartsWith("t:"));
    }
}

/// <summary>P02: cắt vùng đã xóa khỏi đoạn trùng và code hiển thị.</summary>
public class PipelineDisplayTests
{
    private const string Template = "def read_input():\n    data = input().split()\n    return [int(x) for x in data]\n";

    private static string Submission(string name) =>
        Template
        + "def solve_" + name + "(values):  # chú thích A\n"
        + "    best = 0  # chú thích B\n"
        + "    for v in values:\n"
        + "        # chú thích C\n"
        + "        if v > best:\n"
        + "            best = v\n"
        + "    return best\n";

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task Spans_NeverCoverRemovedCharacters(string newline)
    {
        var files = new[] { "a", "b" }.Select(n => new InputFile(n, Submission(n).Replace("\n", newline))).ToList();

        var pair = Assert.Single((await AnalysisPipeline.RunAsync(files, Template, "python")).Pairs);

        foreach (var (file, spans) in new[] { (files[0], pair.Result.SpansA), (files[1], pair.Result.SpansB) })
        {
            Assert.NotEmpty(spans);
            var display = AnalysisPipeline.CleanForDisplay(file.Code, Template, "python");
            Assert.Equal(file.Code.Length, display.Length);
            Assert.DoesNotContain("read_input", display);
            Assert.DoesNotContain("chú thích", display);
            Assert.All(spans, s =>
            {
                var original = TestTokens.Slice(file.Code, s.StartLine, s.StartColumn, s.EndLine, s.EndColumn);
                Assert.Equal(TestTokens.Slice(display, s.StartLine, s.StartColumn, s.EndLine, s.EndColumn), original);
                Assert.False(string.IsNullOrWhiteSpace(original));
            });
        }
    }

    [Fact]
    public void CleanForDisplay_UsesStoredAiRegions_AndFallsBackWhenEmpty()
    {
        var code = Submission("a");

        var byAi = AnalysisPipeline.CleanForDisplay(code, Template, "python", [new CodeSpan(4, 0, 4, 100)]);
        var fallback = AnalysisPipeline.CleanForDisplay(code, Template, "python", []);

        Assert.Contains("read_input", byAi);
        Assert.DoesNotContain("solve_a", byAi);
        Assert.Equal(AnalysisPipeline.CleanForDisplay(code, Template, "python"), fallback);
        Assert.DoesNotContain("read_input", fallback);
    }
}

/// <summary>P03: nhờ AI tìm template (phản hồi giả).</summary>
public class PipelineAiTemplateTests
{
    private sealed class Handler(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        private int _inFlight;
        public int Calls;
        public int MaxInFlight;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Calls);
            var now = Interlocked.Increment(ref _inFlight);
            lock (this) MaxInFlight = Math.Max(MaxInFlight, now);
            try { return await respond(ct); }
            finally { Interlocked.Decrement(ref _inFlight); }
        }
    }

    private static HttpResponseMessage Answer(params string[] ids)
    {
        var content = JsonSerializer.Serialize(new { status = ids.Length > 0 ? "found" : "not_found", candidateIds = ids });
        var body = JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content } } } });
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }

    private static AiTemplateDetector Detector(Handler handler) =>
        new(new DeepSeekClient(new HttpClient(handler), new DeepSeekOptions { ApiKey = "test-key" }));

    private static List<InputFile> Files(int count) =>
        Enumerable.Range(1, count).Select(i => new InputFile($"f{i}", Sources.Sum)).ToList();

    [Theory]
    [InlineData(null)]
    [InlineData(Sources.Sum)] // template khớp sẵn bằng thuật toán
    public async Task AiIsNotCalled_WhenNotNeeded(string? template)
    {
        var handler = new Handler(_ => Task.FromResult(Answer()));

        await AnalysisPipeline.RunAsync(Files(2), template, "python", Detector(handler));

        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task WithoutAi_KeepsFileAndWarns()
    {
        var output = await AnalysisPipeline.RunAsync(Files(2), Sources.ForeignTemplate, "python");

        Assert.Single(output.Pairs);
        Assert.Equal(["f1", "f2"], output.Warnings.Select(w => w.Split(':')[0]));
    }

    [Fact]
    public async Task AiRegions_AreAppliedPerFile_WithWarning()
    {
        var handler = new Handler(_ => Task.FromResult(Answer("C1")));

        var output = await AnalysisPipeline.RunAsync(Files(2), Sources.ForeignTemplate, "python", Detector(handler));

        Assert.Equal(2, handler.Calls);
        Assert.Equal(["f1", "f2"], output.AiTemplateRegions.Keys.Order());
        Assert.Equal(new CodeSpan(1, 0, 1, 18), Assert.Single(output.AiTemplateRegions["f1"])); // "def total(values):"
        Assert.All(output.Warnings, w => Assert.Contains("AI đã tìm thấy 1 vùng", w));
    }

    [Theory]
    [InlineData(false, "kể cả nhờ AI")]
    [InlineData(true, "nhờ AI thất bại")]
    public async Task NoRegionOrError_KeepsFileAndWarns(bool fail, string expected)
    {
        var handler = new Handler(_ => Task.FromResult(fail
            ? new HttpResponseMessage(HttpStatusCode.InternalServerError) { Content = new StringContent("boom") }
            : Answer()));

        var output = await AnalysisPipeline.RunAsync(Files(2), Sources.ForeignTemplate, "python", Detector(handler));

        Assert.Single(output.Pairs);
        Assert.Empty(output.AiTemplateRegions);
        Assert.Equal(2, output.Warnings.Count);
        Assert.All(output.Warnings, w => Assert.Contains(expected, w));
    }

    [Fact]
    public async Task AtMostFourAiCallsRunTogether()
    {
        var release = new TaskCompletionSource();
        var handler = new Handler(async _ => { await release.Task; return Answer(); });

        var run = AnalysisPipeline.RunAsync(Files(5), Sources.ForeignTemplate, "python", Detector(handler));
        for (var i = 0; i < 500 && handler.Calls < 4; i++) await Task.Delay(10);
        await Task.Delay(200); // cho lượt thứ 5 cơ hội chạy nếu không bị chặn
        var startedWhileBlocked = handler.Calls;
        release.SetResult();
        await run.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(4, startedWhileBlocked);
        Assert.Equal(4, handler.MaxInFlight);
        Assert.Equal(5, handler.Calls);
    }

    [Fact]
    public async Task Cancellation_Propagates()
    {
        using var cts = new CancellationTokenSource();
        var handler = new Handler(async ct =>
        {
            cts.Cancel();
            await Task.Delay(Timeout.Infinite, ct);
            return Answer();
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            AnalysisPipeline.RunAsync(Files(1), Sources.ForeignTemplate, "python", Detector(handler), ct: cts.Token));
    }

    [Fact]
    public async Task AiTimeout_KeepsFileAndWarns()
    {
        var handler = new Handler(_ => throw new TaskCanceledException("AI hết giờ", new TimeoutException()));

        var output = await AnalysisPipeline.RunAsync(Files(2), Sources.ForeignTemplate, "python", Detector(handler));

        Assert.Single(output.Pairs);
        Assert.Equal(2, output.Warnings.Count);
        Assert.All(output.Warnings, w => Assert.Contains("nhờ AI thất bại", w));
    }
}

/// <summary>P04: chọn cặp gửi AI.</summary>
public class PairSelectorTests
{
    private static PairOutcome Pair(string a, string b, double jaccard) => new(a, b, new WinnowingResult(jaccard, 0, 0, 1, [], []));

    [Fact]
    public void Default_TakesFrom50Below85_SortedDescending_FilteringBeforeRounding()
    {
        var picked = PairSelector.Select(
            [Pair("a", "b", 0.4999), Pair("c", "d", 0.50), Pair("e", "f", 0.849999), Pair("g", "h", 0.85)],
            [], new PairSelectionOptions());

        Assert.Equal(["e", "c"], picked.Select(p => p.NameA));
    }

    [Fact]
    public void ExcludesPairsInSameIdenticalGroup_KeepsPairAcrossGroups()
    {
        IdenticalGroup[] groups = [new(IdenticalKind.Exact, ["a", "b"]), new(IdenticalKind.Exact, ["c", "d"])];

        var picked = PairSelector.Select([Pair("a", "b", 0.6), Pair("a", "c", 0.6), Pair("c", "d", 0.6)], groups, new());

        Assert.Equal(("a", "c"), (picked.Single().NameA, picked.Single().NameB));
    }

    [Theory]
    [InlineData(29, 30)]
    [InlineData(31, 30)]
    public void AtMostThirty_HighestFirst_TiesKeepInputOrder(int ties, int expected)
    {
        var pairs = Enumerable.Range(0, ties).Select(i => Pair($"a{i}", "b", 0.6)).Append(Pair("top", "b", 0.7)).ToList();

        var picked = PairSelector.Select(pairs, [], new());

        Assert.Equal(expected, picked.Count);
        Assert.Equal(["top", "a0", "a1"], picked.Take(3).Select(p => p.NameA));
    }

    [Fact]
    public void CustomOptions()
    {
        PairOutcome[] pairs = [Pair("a", "b", 0.2), Pair("c", "d", 0.9)];

        Assert.Empty(PairSelector.Select(pairs, [], new PairSelectionOptions { MaxPairs = 0, MinSimilarity = 0, MaxSimilarity = 101 }));
        Assert.Equal("a", PairSelector.Select(pairs, [], new PairSelectionOptions { MinSimilarity = 10, MaxSimilarity = 30 }).Single().NameA);
    }

    [Fact]
    public async Task PipelineRequest_CarriesNamesCleanedCodeScoreAndLines()
    {
        var b = Sources.Sum + "print(total([1, 2, 3]))\nprint(total([4]))\n";
        var output = await AnalysisPipeline.RunAsync([new("a", Sources.Sum + "# ghi chú\n"), new("b", b)], null, "python",
            selection: new PairSelectionOptions { MinSimilarity = 0, MaxSimilarity = 101 });

        var request = Assert.Single(output.AiCandidates);
        var pair = Assert.Single(output.Pairs);
        Assert.Equal(("a", "b", "python"), (request.NameA, request.NameB, request.Language));
        Assert.Null(request.TemplateCode);
        Assert.DoesNotContain("ghi chú", request.CodeA);
        Assert.Equal(b, request.CodeB);
        Assert.Equal(Math.Round(pair.Result.Jaccard * 100, 2), request.Similarity);
        Assert.InRange(request.Similarity, 0.01, 99.99);
        Assert.Equal([new LineRange(1, 6)], request.SegmentsA);
        Assert.Equal(pair.Result.SpansB.Count, request.SegmentsB.Count);
        // Code gốc cả lớp (còn comment) đi kèm để AI đếm tần suất
        Assert.Equal([("a", Sources.Sum + "# ghi chú\n"), ("b", b)],
            request.ClassSubmissions!.Select(s => (s.SubmissionId, s.SourceCode)));
    }
}
