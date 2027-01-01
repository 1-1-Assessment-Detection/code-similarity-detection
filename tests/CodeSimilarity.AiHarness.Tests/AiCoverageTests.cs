using System.Net;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.AIHarness.Normalization;
using CodeSimilarity.AIHarness.Tools;
using CodeSimilarity.Matching;

namespace CodeSimilarity.AiHarness.Tests;

// Bổ sung các nhánh A01–A08 (docs/testing/backend-test-plan.md) mà các test sẵn có chưa phủ.

/// <summary>A01: AiTemplateDetector với phản hồi giả.</summary>
public class AiTemplateDetectorTests
{
    // 4 ứng viên: C1 header, C2 gán, C3 code sinh viên, C4 return
    private const string Code = "def solve(nums):\n    result = []\n    nums.sort()\n    return result";
    private const string Template = "def solve(nums):\n    result = []\n    return result";

    private static string Answer(string status, params string?[] ids) =>
        JsonSerializer.Serialize(new { status, candidateIds = ids });

    private static Task<TemplateDetectResult> DetectAsync(FakeAiProvider fake, string code = Code, string template = Template) =>
        new AiTemplateDetector(fake.CreateClient()).DetectAsync(template, code, "python");

    [Fact]
    public async Task SortsDeduplicatesRejectsAndMergesAdjacent()
    {
        var fake = new FakeAiProvider().Reply(Answer("found", "C4", " C2 ", "C1", "C2", "C9", null));

        var result = await DetectAsync(fake);

        Assert.True(result.HasTemplate);
        Assert.Equal("found", result.Status);
        Assert.Equal(["C1", "C2", "C4"], result.Candidates.Select(c => c.Id));
        Assert.Equal(["C9", ""], result.RejectedIds);
        Assert.Equal(6, result.RawIds.Count);
        Assert.Equal(2, result.Regions.Count);
        Assert.Equal(["C1", "C2"], result.Regions[0].CandidateIds);
        Assert.Equal((1, 0, 2, 15), Coordinates(result.Regions[0]));
        Assert.Equal(["C4"], result.Regions[1].CandidateIds);
        Assert.Equal((4, 4, 4, 17), Coordinates(result.Regions[1]));
    }

    private static (int, int, int, int) Coordinates(CoveredRegion r) => (r.StartLine, r.StartColumn, r.EndLine, r.EndColumn);

    [Theory]
    [InlineData("""{"status":"not_found","candidateIds":[]}""")]
    [InlineData("""{"status":"found","candidateIds":["C99"]}""")]
    public async Task NoValidId_HasNoTemplate(string answer)
    {
        var result = await DetectAsync(new FakeAiProvider().Reply(answer));

        Assert.False(result.HasTemplate);
        Assert.Empty(result.Regions);
    }

    [Theory]
    [InlineData("không phải json")]
    [InlineData("null")]
    public async Task UnreadableAnswer_Throws(string answer)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => DetectAsync(new FakeAiProvider().Reply(answer)));
    }

    [Fact]
    public async Task Prompt_HasNonceTagsNumberedLines_AndCodeIsNotReplacedTwice()
    {
        var fake = new FakeAiProvider().Reply(Answer("not_found"));

        await DetectAsync(fake, "x = '{CANDIDATES} {NONCE}'\r\ny = 1", "t = '{SUBMISSION}'");

        var request = fake.Requests.Single().RootElement;
        Assert.Equal("json_object", request.GetProperty("response_format").GetProperty("type").GetString());
        var system = request.GetProperty("messages")[0].GetProperty("content").GetString()!;
        var user = request.GetProperty("messages")[1].GetProperty("content").GetString()!;
        var nonce = System.Text.RegularExpressions.Regex.Match(user, "<template_([0-9a-f]{16})>").Groups[1].Value;
        Assert.NotEqual("", nonce);
        Assert.Contains($"</submission_{nonce}>", user);
        Assert.Contains(nonce, system);
        Assert.Contains("1: x = '{CANDIDATES} {NONCE}'\n2: y = 1", user);
        Assert.Contains("t = '{SUBMISSION}'", user);
        Assert.Contains("[C2] lines 2-2:\ny = 1", user);
    }
}

/// <summary>A02: AiProviderClient.</summary>
public class AiProviderClientExtraTests
{
    private sealed class Capture(string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
            });
        }
    }

    private const string Ok = """{"choices":[{"message":{"role":"assistant","content":"ok"}}]}""";

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingKey_Throws(string key)
    {
        Assert.Throws<InvalidOperationException>(() => new AiProviderClient(new HttpClient(), new AiProviderOptions { ApiKey = key }));
    }

    [Theory]
    [InlineData(null, "https://ai.test/v1/chat/completions")]
    [InlineData("https://proxy.test", "https://proxy.test/chat/completions")]
    public async Task UsesPathAuthorizationAndExistingBaseAddress(string? baseAddress, string expected)
    {
        var handler = new Capture(Ok);
        var http = new HttpClient(handler);
        if (baseAddress != null) http.BaseAddress = new Uri(baseAddress);

        var completion = await new AiProviderClient(http, new AiProviderOptions { ApiKey = "test-key", BaseUrl = "https://ai.test/v1", Model = "test-model" })
            .CompleteAsync([ChatMessage.User("hi")]);

        Assert.Equal(expected, handler.Request!.RequestUri!.ToString());
        Assert.Equal("Bearer test-key", handler.Request.Headers.Authorization!.ToString());
        Assert.Null(completion.Usage);
    }

    [Fact]
    public async Task Chat_InvokesCallbacks()
    {
        var client = new FakeAiProvider().Reply("trả lời").CreateClient();
        var log = new List<string>();
        client.OnRequest = (system, user) => log.Add(system + "|" + user);
        client.OnResponse = log.Add;

        await client.ChatAsync("s", "u");

        Assert.Equal(["s|u", "trả lời"], log);
    }

    [Theory]
    [InlineData("""{"choices":[]}""")]
    [InlineData("{}")]
    [InlineData("""{"choices":[{"message":{"role":"assistant","content":null}}]}""")]
    public async Task NoContent_Throws(string body)
    {
        var client = new AiProviderClient(new HttpClient(new Capture(body)), new AiProviderOptions { ApiKey = "k", BaseUrl = "https://ai.test/v1", Model = "m" });

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.ChatAsync("s", "u"));
    }

    [Fact]
    public async Task Cancellation_Propagates()
    {
        var client = new FakeAiProvider().Reply("x").CreateClient();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.ChatAsync("s", "u", cancellationToken: new CancellationToken(true)));
    }
}

/// <summary>A03: prompt.</summary>
public class PromptExtraTests
{
    [Fact]
    public void Load_AcceptsBothSeparators_AndNormalizesLineEndings()
    {
        var text = PromptLibrary.Load("PairCheck/v2/system.txt");

        Assert.Equal(text, PromptLibrary.Load("PairCheck\\v2\\system.txt"));
        Assert.DoesNotContain("\r", text);
        Assert.False(text.EndsWith('\n'));
        Assert.Throws<FileNotFoundException>(() => PromptLibrary.Load("PairCheck/v2/khong-co.txt"));
    }

    [Theory]
    [InlineData("vi-VN")]
    [InlineData("en-US")]
    public async Task Similarity_IsLocaleIndependent_AndTrailingNewlineIsNotALine(string culture)
    {
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo(culture);
        try
        {
            var fake = new FakeAiProvider().Reply("""{"risk_level":"low","matched_lines":[],"ai_explanation":"Khác nhau."}""");
            var request = PairCheckToolsTests.Request() with { Similarity = 62.5, CodeA = "int a;\rint b;\r\n" };

            // v4 là bản cuối còn cho AI xem điểm thuật toán
            await new AiPairChecker(fake.CreateClient(), "v4").RunAsync(request);

            var user = fake.Requests[0].RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!;
            Assert.Contains("Lớp 1: 62.5%", user);
            Assert.Contains("Bài A có 2 dòng", user);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }
}

/// <summary>A04: vòng lặp chấm cặp.</summary>
public class AiPairCheckerExtraTests
{
    private const string Valid = """{"risk_level":"medium","similarity_percent":55,"matched_lines":[{"from_line":1,"to_line":1}],"matched_lines_b":[{"from_line":2,"to_line":2}],"ai_explanation":"Giống một đoạn."}""";

    private sealed class Throwing(Func<CancellationToken, Exception> error) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromException<HttpResponseMessage>(error(ct));
    }

    private static AiPairChecker Checker(HttpMessageHandler handler) =>
        new(new AiProviderClient(new HttpClient(handler), new AiProviderOptions { ApiKey = "k", BaseUrl = "https://ai.test/v1", Model = "m" }));

    [Fact]
    public async Task Timeout_ReturnsFailure()
    {
        var run = await Checker(new Throwing(_ => new TaskCanceledException("hết giờ"))).RunAsync(PairCheckToolsTests.Request());

        Assert.False(run.Result.Success);
        Assert.Contains("hết giờ", run.Result.Error);
    }

    [Fact]
    public async Task CallerCancellation_Propagates()
    {
        using var cts = new CancellationTokenSource();
        var checker = Checker(new Throwing(_ => { cts.Cancel(); return new TaskCanceledException(); }));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => checker.CheckAsync(PairCheckToolsTests.Request(), cts.Token));
    }

    [Fact]
    public async Task LongToolResult_IsTruncatedInLog_ButSentInFullToAi()
    {
        var longTemplate = new string('t', 3000);
        var fake = new FakeAiProvider().CallTool("c1", TemplateCodeTool.ToolName).Reply(Valid);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(PairCheckToolsTests.Request(longTemplate));

        var logged = run.Attempts[0].ToolCalls.Single().Result;
        Assert.Equal(2003, logged.Length);
        Assert.EndsWith("...", logged);
        var messages = fake.Requests[1].RootElement.GetProperty("messages");
        Assert.Equal(longTemplate, messages[messages.GetArrayLength() - 1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task EachAttempt_CountsItsOwnTokens_AndLinesOfBothSubmissionsComeFromAi()
    {
        var fake = new FakeAiProvider().Reply("sai", 11, 1).Reply(Valid, 22, 2);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(PairCheckToolsTests.Request());

        Assert.Equal([(11, 1), (22, 2)], run.Attempts.Select(a => (a.PromptTokens, a.CompletionTokens)));
        Assert.Equal([new LineRange(1, 1)], run.Result.MatchedLinesA);
        Assert.Equal([new LineRange(2, 2)], run.Result.MatchedLinesB);
    }

    [Fact]
    public async Task ToolCallAfterLimit_IsNotExecuted_AndCountsAsInvalidAttempt()
    {
        var fake = new FakeAiProvider();
        for (var i = 0; i <= AiPairChecker.MaxToolRounds; i++) fake.CallTool($"c{i}", TemplateCodeTool.ToolName);
        fake.Reply(Valid);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(PairCheckToolsTests.Request());

        Assert.True(run.Result.Success);
        Assert.Equal(2, run.Result.Attempts);
        Assert.StartsWith("LỖI", run.Attempts[0].ToolCalls[^1].Result);
    }
}

/// <summary>A05: Self-check.</summary>
public class SelfCheckExtraTests
{
    private static IReadOnlyList<string> Validate(string explanation) => SelfCheck.Validate(
        JsonSerializer.Serialize(new { risk_level = "low", matched_lines = Array.Empty<object>(), ai_explanation = explanation }), 3, 3);

    [Theory]
    [InlineData(System.Text.NormalizationForm.FormC)]
    [InlineData(System.Text.NormalizationForm.FormD)]
    public void Vietnamese_BothNormalizationForms_Accepted(System.Text.NormalizationForm form)
    {
        Assert.Empty(Validate("Đoạn mã trùng lặp ở cả hai bài, chỉ đổi tên biến.".Normalize(form)));
    }

    [Theory]
    [InlineData("a × b ÷ c ≤ d ≠ e ≈ f ∞ • … · ± −", true)]
    [InlineData("dòng 1\nvà\tdòng 2", true)]
    [InlineData("vui 😀", false)]
    [InlineData("π", false)]
    public void AllowedCharacterSet(string explanation, bool allowed)
    {
        Assert.Equal(allowed, Validate(explanation).Count == 0);
    }

    [Theory]
    [InlineData("""[{"from_line":1,"to_line":1,"from_line":2}]""")]
    public void DuplicatedRangeField_IsRejected(string lines)
    {
        var errors = SelfCheck.Validate($$"""{"risk_level":"low","matched_lines":{{lines}},"ai_explanation":"ổn"}""", 3, 3);

        Assert.Contains("đúng 2 trường", Assert.Single(errors));
    }
}

/// <summary>A06: PairCheckTools.</summary>
public class PairCheckToolsExtraTests
{
    [Fact]
    public void Ranges_OutsideOrReversed_AreDropped_AndStartIsClamped()
    {
        var request = PairCheckToolsTests.Request() with
        {
            SegmentsA = [new LineRange(9, 12), new LineRange(3, 2), new LineRange(-3, 1)],
            SegmentsB = [],
        };

        var json = JsonDocument.Parse(new PairCheckTools(request, null).Execute(SimilarSnippetTool.ToolName, "{}")).RootElement;

        var only = Assert.Single(json.GetProperty("bai_a").EnumerateArray());
        Assert.Equal("1: int a = 1;", only.GetProperty("code").GetString());
        Assert.Empty(json.GetProperty("bai_b").EnumerateArray());
    }

    [Fact]
    public void Frequency_RatioHasThreeDecimals_AndEmptyOrMissingSnippetAreExplained()
    {
        var session = new ScanSessionContext("s", "a", SourceLanguage.Cpp, null,
            [new("1", "int a;"), new("2", "int b;"), new("3", "return 0;")]);
        var tools = new PairCheckTools(PairCheckToolsTests.Request() with { CodeA = "int a;\n// c\nwhile" }, session);
        JsonElement Run(int line) => JsonDocument.Parse(tools.Execute(ClassFrequencyTool.ToolName,
            JsonSerializer.Serialize(new { bai = "A", from_line = line, to_line = line }))).RootElement;

        Assert.Equal(0.333, Run(1).GetProperty("ty_le").GetDouble());
        Assert.Contains("rỗng", Run(2).GetProperty("ghi_chu").GetString());
        Assert.Contains("Không bài nào", Run(3).GetProperty("ghi_chu").GetString());
        Assert.StartsWith("LỖI", tools.Execute(ClassFrequencyTool.ToolName, """{"bai":"A","from_line":"1","to_line":1}"""));
        Assert.StartsWith("LỖI", tools.Execute(ClassFrequencyTool.ToolName, ""));
    }

    [Fact]
    public void EmptyClassContext_HasNoFrequencyTool()
    {
        var empty = new ScanSessionContext("s", "a", SourceLanguage.Cpp, null, []);

        Assert.Equal(2, new PairCheckTools(PairCheckToolsTests.Request(), empty).Definitions.Count);
    }
}

/// <summary>A07: chuẩn hóa và đếm tần suất.</summary>
public class SnippetNormalizerTests
{
    private static IReadOnlyList<string> Cpp(string source) => SnippetNormalizer.Tokenize(source, SourceLanguage.Cpp);
    private static IReadOnlyList<string> Py(string source) => SnippetNormalizer.Tokenize(source, SourceLanguage.Python);

    [Fact]
    public void Cpp_Literals_Numbers_Operators()
    {
        Assert.Equal(["x", "<<=", "1.5e+3", ";"], Cpp("\uFEFFx <<= 1.5e+3;"));
        Assert.Equal(["0x1e", "+", "2"], Cpp("0x1e+2"));
        Assert.Equal([".5", "->*", "p", "<=>", "q"], Cpp(".5 ->* p <=> q"));
        Assert.Equal(["R\"(a // \" b)\"", ";"], Cpp("R\"(a // \" b)\";"));
        Assert.Equal(["'\\''", "\"a\\\"b\""], Cpp("'\\'' \"a\\\"b\""));
        Assert.Equal(["a"], Cpp("a /* chưa đóng"));
    }

    [Theory]
    [InlineData("f'{x} # y'")]
    [InlineData("rb\"\\n\"")]
    [InlineData("BR'x'")]
    [InlineData("u'x'")]
    [InlineData("\"\"\"a\n# b\"\"\"")]
    [InlineData("'''chưa đóng # b")]
    public void Python_PrefixedAndTripleStrings_AreOneToken(string literal)
    {
        Assert.Equal([literal], Py(literal));
    }

    [Fact]
    public void Python_InvalidPrefix_IsIdentifierThenString()
    {
        Assert.Equal(["uf", "'x'"], Py("uf'x'"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Blank_ReturnsNoTokens(string? source)
    {
        Assert.Empty(Cpp(source!));
    }

    [Fact]
    public void InvalidEnums_Throw()
    {
        var session = new ScanSessionContext("s", "a", SourceLanguage.Cpp, null, []);

        Assert.Throws<ArgumentOutOfRangeException>(() => SnippetNormalizer.Tokenize("x", (SourceLanguage)9));
        Assert.Throws<ArgumentOutOfRangeException>(() => SnippetNormalizer.Tokenize("x", SourceLanguage.Cpp, (FrequencyMatchMode)9));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ClassFrequencyTool().Count(session, "x", (FrequencyMatchMode)9));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ClassFrequencyTool().Prepare(session, (FrequencyMatchMode)9));
    }

    [Fact]
    public void CountForSession_AmbiguousOrNull_Throws()
    {
        var tool = new ClassFrequencyTool();
        var session = new ScanSessionContext("s", "a", SourceLanguage.Cpp, null, []);

        Assert.Throws<InvalidOperationException>(() => tool.CountForSession([session, session], "s", "a", SourceLanguage.Cpp, "x"));
        Assert.Throws<ArgumentNullException>(() => tool.CountForSession(null!, "s", "a", SourceLanguage.Cpp, "x"));
        Assert.ThrowsAny<ArgumentException>(() => tool.CountForSession([session], " ", "a", SourceLanguage.Cpp, "x"));
    }

    [Fact]
    public void Count_MatchesNaiveSearch_OnSmallPatterns()
    {
        // Đối chiếu KMP với tìm tuần tự trên mọi chuỗi ngắn từ 2 ký hiệu
        static IEnumerable<string[]> Words(int length) => length == 0
            ? [[]]
            : Words(length - 1).SelectMany(w => new[] { "a", "b" }, (w, c) => w.Append(c).ToArray());
        var texts = Words(6).Select((w, i) => new SessionSubmission($"s{i:00}", string.Join(' ', w))).ToList();
        var index = new ClassFrequencyTool().Prepare(new ScanSessionContext("s", "a", SourceLanguage.Cpp, null, texts));

        foreach (var pattern in Words(1).Concat(Words(2)).Concat(Words(3)).Concat(Words(4)))
        {
            var query = string.Join(' ', pattern);
            var expected = texts.Where(t => $" {t.SourceCode} ".Contains($" {query} ")).Select(t => t.SubmissionId);

            Assert.Equal(expected, index.Count(query).MatchedSubmissionIds);
        }
    }
}

/// <summary>A08: cắt đoạn và đọc template.</summary>
public sealed class SnippetAndTemplateExtraTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("csd-template-");

    public void Dispose() => _root.Delete(recursive: true);

    [Fact]
    public void Snippet_UpToLastColumnOfLastLine()
    {
        var result = SimilarSnippetTool.Read(new("A", "ab\ncd"), [new CodeSpan(1, 0, 2, 2)], new("B", "x"), []);

        Assert.Equal("ab\ncd", result.A.Single().Text);
    }

    [Fact]
    public void Template_EmptyFile_Throws_MissingFileIsNull()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root.FullName, "dataset", "python", "de_1"));
        var session = new ScanSessionContext("s", "de_1", SourceLanguage.Python, null, []);

        Assert.Null(TemplateCodeTool.Read(session, _root.FullName));
        File.WriteAllText(Path.Combine(folder.FullName, "template.py"), "  \n");
        Assert.Throws<InvalidDataException>(() => TemplateCodeTool.Read(session, _root.FullName));
    }
}
