using System.Net;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.AIHarness.Tools;
using Microsoft.Extensions.DependencyInjection;

namespace CodeSimilarity.AiHarness.Tests;

public class AiPairCheckerTests
{
    // Định dạng của bản prompt đang dùng (có dòng bài B): bài A có 4 dòng, bài B có 3 dòng
    private const string Valid = """{"risk_level":"high","similarity_percent":91,"matched_lines":[{"from_line":2,"to_line":3}],"matched_lines_b":[{"from_line":1,"to_line":3}],"ai_explanation":"Bài A và Bài B trùng gần nguyên văn, chỉ đổi tên biến."}""";
    private const string BadLines = """{"risk_level":"high","similarity_percent":91,"matched_lines":[{"from_line":2,"to_line":99}],"matched_lines_b":[{"from_line":1,"to_line":3}],"ai_explanation":"Bài A và Bài B giống nhau."}""";

    private static PairCheckRequest Request() => PairCheckToolsTests.Request();

    // Prompt v3, v4 có dòng của bài B nhưng chưa có số phần trăm
    private const string ValidV3 = """{"risk_level":"high","matched_lines":[{"from_line":2,"to_line":3}],"matched_lines_b":[{"from_line":1,"to_line":3}],"ai_explanation":"Bài A và Bài B trùng gần nguyên văn, chỉ đổi tên biến."}""";
    private const string BadLinesV3 = """{"risk_level":"high","matched_lines":[{"from_line":2,"to_line":3}],"matched_lines_b":[{"from_line":2,"to_line":9}],"ai_explanation":"Bài A và Bài B giống nhau."}""";

    // v2 chỉ có 3 trường, không có dòng bài B
    private const string ValidV2 = """{"risk_level":"high","matched_lines":[{"from_line":2,"to_line":3}],"ai_explanation":"Bài A và Bài B trùng gần nguyên văn, chỉ đổi tên biến."}""";

    [Fact]
    public async Task V3_UsesAiLinesForB()
    {
        var fake = new FakeAiProvider().Reply(ValidV3);

        var result = await new AiPairChecker(fake.CreateClient(), "v3").CheckAsync(Request());

        Assert.True(result.Success);
        Assert.Equal([new LineRange(1, 3)], result.MatchedLinesB);
    }

    [Fact]
    public async Task V2_KeepsLayer1SegmentsForB()
    {
        var fake = new FakeAiProvider().Reply(ValidV2);

        var result = await new AiPairChecker(fake.CreateClient(), "v2").CheckAsync(Request());

        Assert.True(result.Success);
        Assert.Equal([new LineRange(1, 2)], result.MatchedLinesB);
    }

    [Fact]
    public async Task V3_WrongBLines_RetryMentionsBField()
    {
        var fake = new FakeAiProvider().Reply(BadLinesV3).Reply(ValidV3);

        var run = await new AiPairChecker(fake.CreateClient(), "v3").RunAsync(Request());

        Assert.True(run.Result.Success);
        Assert.Equal(2, run.Result.Attempts);
        var retry = Last(Messages(fake, 1)).GetProperty("content").GetString()!;
        Assert.Contains("matched_lines_b[1]", retry);
        Assert.Contains("matched_lines_b là số dòng của Bài B, nằm trong khoảng 1 đến 3", retry);
    }

    [Fact]
    public async Task V5_ReturnsPercentFromAi()
    {
        var fake = new FakeAiProvider().Reply(Valid);

        var result = await new AiPairChecker(fake.CreateClient(), "v5").CheckAsync(Request());

        Assert.Equal(91, result.SimilarityPercent);
    }

    [Fact]
    public async Task V4_HasNoPercent()
    {
        var fake = new FakeAiProvider().Reply(ValidV3);

        var result = await new AiPairChecker(fake.CreateClient(), "v4").CheckAsync(Request());

        Assert.True(result.Success);
        Assert.Null(result.SimilarityPercent);
    }

    [Fact]
    public async Task V5_PercentNotMatchingLevel_IsSentBack()
    {
        var fake = new FakeAiProvider().Reply(Valid.Replace("91", "30")).Reply(Valid);

        var run = await new AiPairChecker(fake.CreateClient(), "v5").RunAsync(Request());

        Assert.Equal(91, run.Result.SimilarityPercent);
        Assert.Equal(2, run.Result.Attempts);
        var retry = Last(Messages(fake, 1)).GetProperty("content").GetString()!;
        Assert.Contains("\"similarity_percent\" = 30", retry);
        Assert.Contains("(risk_level, similarity_percent, matched_lines, matched_lines_b, ai_explanation)", retry);
    }

    // AI phải tự chấm: thấy điểm thuật toán thì dễ chấm theo, so sánh hai số mất ý nghĩa
    [Fact]
    public async Task V5_DoesNotShowLayer1ScoreToAi()
    {
        var fake = new FakeAiProvider().Reply(Valid);

        await new AiPairChecker(fake.CreateClient(), "v5").RunAsync(Request() with { Similarity = 63.47 });

        Assert.DoesNotContain("63.47", Messages(fake, 0).ToString());
    }

    private static JsonElement Messages(FakeAiProvider fake, int request) => fake.Requests[request].RootElement.GetProperty("messages");

    private static JsonElement Last(JsonElement array) => array[array.GetArrayLength() - 1];

    [Fact]
    public async Task ToolCallThenValidAnswer_Succeeds_AndLogsToolCallAndTokens()
    {
        var fake = new FakeAiProvider()
            .CallTool("call_1", SimilarSnippetTool.ToolName, "{}", promptTokens: 100, completionTokens: 10)
            .Reply(Valid, promptTokens: 150, completionTokens: 40);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request());

        Assert.True(run.Result.Success);
        Assert.Equal("high", run.Result.RiskLevel);
        Assert.Equal([new LineRange(2, 3)], run.Result.MatchedLinesA);
        Assert.Equal([new LineRange(1, 3)], run.Result.MatchedLinesB);
        Assert.Equal(PairCheckPrompt.CurrentVersion, run.Result.PromptVersion);
        Assert.Equal(1, run.Result.Attempts);
        Assert.Contains("đổi tên biến", run.Result.Explanation);

        var attempt = Assert.Single(run.Attempts);
        Assert.Equal(1, attempt.AttemptNo);
        Assert.Null(attempt.ValidationError);
        Assert.Equal(Valid, attempt.RawResponse);
        Assert.Equal(250, attempt.PromptTokens);
        Assert.Equal(50, attempt.CompletionTokens);
        var call = Assert.Single(attempt.ToolCalls);
        Assert.Equal(SimilarSnippetTool.ToolName, call.Name);
        Assert.Contains("bai_a", call.Result);

        var first = fake.Requests[0].RootElement;
        Assert.Equal(2, first.GetProperty("tools").GetArrayLength());
        Assert.Equal("json_object", first.GetProperty("response_format").GetProperty("type").GetString());
        var toolMessage = Last(Messages(fake, 1));
        Assert.Equal("tool", toolMessage.GetProperty("role").GetString());
        Assert.Equal("call_1", toolMessage.GetProperty("tool_call_id").GetString());
    }

    [Fact]
    public async Task Attempt_SumsCacheHitTokens_AcrossToolRounds()
    {
        var fake = new FakeAiProvider()
            .CallTool("call_1", SimilarSnippetTool.ToolName, "{}", promptTokens: 100, cacheHitTokens: 80)
            .Reply(Valid, promptTokens: 150, cacheHitTokens: 120);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request());

        var attempt = Assert.Single(run.Attempts);
        Assert.Equal(250, attempt.PromptTokens);
        Assert.Equal(200, attempt.CacheHitTokens);
    }

    [Fact]
    public void Usage_ReadsCacheHitTokens_OpenAiStyle()
    {
        var usage = JsonSerializer.Deserialize<Usage>(
            """{"prompt_tokens":100,"completion_tokens":5,"prompt_tokens_details":{"cached_tokens":64}}""")!;
        Assert.Equal(64, usage.CacheHitTokens);
    }

    [Fact]
    public async Task Prompt_HasNumberedCode_AndNoLeftoverPlaceholders()
    {
        var fake = new FakeAiProvider().Reply(Valid);
        await new AiPairChecker(fake.CreateClient()).RunAsync(Request());

        var messages = Messages(fake, 0);
        var system = messages[0].GetProperty("content").GetString()!;
        var user = messages[1].GetProperty("content").GetString()!;
        Assert.DoesNotContain("{NONCE}", system);
        // Phần hướng dẫn phải giống hệt nhau giữa các cặp thì dịch vụ AI mới dùng lại được bộ đệm
        Assert.Equal(PairCheckPrompt.Load(PairCheckPrompt.CurrentVersion).System, system);
        var nonce = System.Text.RegularExpressions.Regex.Match(user, "MÃ của lượt này: ([0-9a-f]{12})").Groups[1].Value;
        Assert.Contains($"<submission_a_{nonce}>", user);
        Assert.True(user.IndexOf("MÃ của lượt này", StringComparison.Ordinal) < user.IndexOf("<submission_a_", StringComparison.Ordinal));
        foreach (var placeholder in new[] { "{NONCE}", "{LANGUAGE}", "{SIMILARITY}", "{LINES_A}", "{LINES_B}", "{CODE_A}", "{CODE_B}" })
            Assert.DoesNotContain(placeholder, user);
        Assert.Contains("Bài A có 4 dòng, Bài B có 3 dòng", user);
        Assert.Contains("1: int a = 1;", user);
        Assert.Contains("3: int z = x + y;", user);
        Assert.DoesNotContain("A.cpp", user);
    }

    [Fact]
    public async Task PlaceholderTextInsideStudentCode_IsNotReplaced()
    {
        var fake = new FakeAiProvider().Reply(Valid);
        var request = Request() with { CodeA = "// {CODE_B} {NONCE}\nint a = 1;" };

        await new AiPairChecker(fake.CreateClient()).RunAsync(request);

        var user = Messages(fake, 0)[1].GetProperty("content").GetString()!;
        Assert.Contains("1: // {CODE_B} {NONCE}", user);
    }

    [Fact]
    public async Task WrongLineNumbers_AreSentBackToAi_ThenFixed()
    {
        var fake = new FakeAiProvider().Reply(BadLines).Reply(Valid);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request());

        Assert.True(run.Result.Success);
        Assert.Equal(2, run.Result.Attempts);
        Assert.Equal(2, run.Attempts.Count);
        Assert.NotNull(run.Attempts[0].ValidationError);
        Assert.Null(run.Attempts[1].ValidationError);

        var retry = Last(Messages(fake, 1));
        Assert.Equal("user", retry.GetProperty("role").GetString());
        Assert.Contains(run.Attempts[0].ValidationError!, retry.GetProperty("content").GetString());
    }

    [Fact]
    public async Task ThreeInvalidAnswers_Fail()
    {
        var fake = new FakeAiProvider().Reply(BadLines).Reply("not json").Reply("""{"risk_level":"very high"}""");

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request());

        Assert.False(run.Result.Success);
        Assert.Equal(3, run.Result.Attempts);
        Assert.Equal(3, run.Attempts.Count);
        Assert.All(run.Attempts, a => Assert.NotNull(a.ValidationError));
        Assert.NotNull(run.Result.Error);
        Assert.Equal(3, fake.Requests.Count);
    }

    [Fact]
    public async Task TooManyToolCalls_StopsOfferingTools()
    {
        var fake = new FakeAiProvider();
        for (var i = 0; i < AiPairChecker.MaxToolRounds; i++) fake.CallTool($"call_{i}", TemplateCodeTool.ToolName);
        fake.Reply(Valid);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request());

        Assert.True(run.Result.Success);
        Assert.Equal(AiPairChecker.MaxToolRounds, run.Attempts[0].ToolCalls.Count);
        var final = fake.Requests[AiPairChecker.MaxToolRounds].RootElement;
        Assert.False(final.TryGetProperty("tools", out _));
        Assert.Equal("user", Last(final.GetProperty("messages")).GetProperty("role").GetString());
    }

    [Fact]
    public async Task UnknownTool_GetsErrorText_AndRunContinues()
    {
        var fake = new FakeAiProvider().CallTool("call_1", "xoa_bai_nop").Reply(Valid);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request());

        Assert.True(run.Result.Success);
        Assert.StartsWith("LỖI", Last(Messages(fake, 1)).GetProperty("content").GetString());
    }

    [Fact]
    public async Task ClassContext_OffersFrequencyTool()
    {
        var fake = new FakeAiProvider().Reply(Valid);
        var session = new ScanSessionContext("scan", "problem_1", SourceLanguage.Cpp, null,
            [new SessionSubmission("A.cpp", "int a;"), new SessionSubmission("B.cpp", "int b;")]);

        await new AiPairChecker(fake.CreateClient()).RunAsync(Request(), session);

        Assert.Equal(3, fake.Requests[0].RootElement.GetProperty("tools").GetArrayLength());
    }

    private const string Low = """{"risk_level":"low","similarity_percent":10,"matched_lines":[],"matched_lines_b":[],"ai_explanation":"Bài A và Bài B khác nhau."}""";

    // Bằng chứng chỉ là 1/4 dòng của bài A (Valid thì phủ 2/4 dòng)
    private const string HighOnePart = """{"risk_level":"high","similarity_percent":80,"matched_lines":[{"from_line":2,"to_line":2}],"matched_lines_b":[{"from_line":1,"to_line":1}],"ai_explanation":"Bài A và Bài B trùng một đoạn."}""";

    private static ScanSessionContext ClassOfThree() => new("scan", "problem_1", SourceLanguage.Cpp, null,
        [new SessionSubmission("A.cpp", "int a;"), new SessionSubmission("B.cpp", "int b;"), new SessionSubmission("C.cpp", "int c;")]);

    [Fact]
    public async Task HighWithoutCountingFrequency_IsSentBackOnce()
    {
        var fake = new FakeAiProvider().Reply(HighOnePart)
            .CallTool("call_1", ClassFrequencyTool.ToolName, """{"bai":"A","from_line":1,"to_line":1}""").Reply(Low);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request(), ClassOfThree());

        Assert.Equal("low", run.Result.RiskLevel);
        Assert.Equal(2, run.Attempts.Count);
        Assert.Contains(ClassFrequencyTool.ToolName, run.Attempts[0].ValidationError);
        Assert.Contains(ClassFrequencyTool.ToolName, Last(Messages(fake, 1)).GetProperty("content").GetString());
    }

    // Chép từ nửa bài trở lên thì là high dù đoạn đó phổ biến trong lớp, nên đếm tần suất không đổi được kết luận
    [Fact]
    public async Task HighCoveringHalfOfTheCode_IsAcceptedWithoutCounting()
    {
        var fake = new FakeAiProvider().Reply(Valid);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request(), ClassOfThree());

        Assert.Equal("high", run.Result.RiskLevel);
        Assert.Null(Assert.Single(run.Attempts).ValidationError);
    }

    [Fact]
    public async Task Coverage_IgnoresBlankAndBraceOnlyLines()
    {
        var fake = new FakeAiProvider().Reply(HighOnePart); // dòng 2 là 1 trong 2 dòng có code
        var request = Request() with { CodeA = "{\nint a = 1;\n\n  }\n\nreturn a;\n}" };

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(request, ClassOfThree());

        Assert.Single(run.Attempts);
    }

    [Theory]
    [InlineData("medium", """{"from_line":2,"to_line":3}""")] // medium luôn phải đếm, dù đoạn trùng dài
    [InlineData("high", """{"from_line":2,"to_line":2},{"from_line":2,"to_line":2}""")] // một dòng liệt kê hai lần chỉ tính một
    [InlineData("high", "")]
    public async Task OtherUncountedAnswers_AreStillSentBack(string risk, string linesA)
    {
        var answer = $$"""{"risk_level":"{{risk}}","similarity_percent":{{(risk == "high" ? 80 : 60)}},"matched_lines":[{{linesA}}],"matched_lines_b":[],"ai_explanation":"Bài A và Bài B trùng một đoạn."}""";
        var fake = new FakeAiProvider().Reply(answer).Reply(answer);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request(), ClassOfThree());

        Assert.Equal(2, run.Attempts.Count);
        Assert.Contains(ClassFrequencyTool.ToolName, run.Attempts[0].ValidationError);
    }

    [Fact]
    public async Task HighWithoutCountingFrequency_AiStillRefuses_KeepsAnswer()
    {
        var fake = new FakeAiProvider().Reply(HighOnePart).Reply(HighOnePart);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request(), ClassOfThree());

        Assert.True(run.Result.Success);
        Assert.Equal("high", run.Result.RiskLevel);
        Assert.Equal(2, fake.Requests.Count);
    }

    [Fact]
    public async Task HighWithoutCountingFrequency_AiFailsAfterwards_KeepsFirstAnswer()
    {
        var fake = new FakeAiProvider().Reply(HighOnePart).Fail(HttpStatusCode.TooManyRequests);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request(), ClassOfThree());

        Assert.True(run.Result.Success);
        Assert.Equal("high", run.Result.RiskLevel);
        Assert.Equal(2, run.Attempts.Count);
    }

    [Fact]
    public async Task FrequencyAlreadyCounted_OrLow_IsNotSentBack()
    {
        var counted = new FakeAiProvider().CallTool("call_1", ClassFrequencyTool.ToolName, """{"bai":"A","from_line":1,"to_line":1}""").Reply(HighOnePart);
        var low = new FakeAiProvider().Reply(Low);

        Assert.Single((await new AiPairChecker(counted.CreateClient()).RunAsync(Request(), ClassOfThree())).Attempts);
        Assert.Single((await new AiPairChecker(low.CreateClient()).RunAsync(Request(), ClassOfThree())).Attempts);
    }

    [Fact]
    public async Task HttpError_FailsWithErrorAndLog()
    {
        var fake = new FakeAiProvider().Fail(HttpStatusCode.InternalServerError);

        var run = await new AiPairChecker(fake.CreateClient()).RunAsync(Request());

        Assert.False(run.Result.Success);
        Assert.Contains("500", run.Result.Error);
        Assert.Single(run.Attempts);
    }

    [Fact]
    public async Task CheckAsync_ImplementsIPairChecker()
    {
        var fake = new FakeAiProvider().Reply(Valid);
        IPairChecker checker = new AiPairChecker(fake.CreateClient());

        var result = await checker.CheckAsync(Request());

        Assert.True(result.Success);
        Assert.Equal("high", result.RiskLevel);
    }
}

public class AiPairCheckerRegistrationTests
{
    [Fact]
    public void DependencyInjection_CanCreateAiPairChecker()
    {
        // Giống đăng ký trong Program.cs: constructor có tham số mặc định (promptVersion) vẫn tạo được
        var services = new ServiceCollection();
        services.AddSingleton(new AiProviderOptions { ApiKey = "test-key", BaseUrl = "https://ai.test/v1", Model = "test-model" });
        services.AddHttpClient<AiProviderClient>();
        services.AddTransient<IPairChecker, AiPairChecker>();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<AiPairChecker>(provider.GetRequiredService<IPairChecker>());
    }
}

public class AiPairCheckerApiPathTests
{
    private const string Valid = """{"risk_level":"low","similarity_percent":10,"matched_lines":[],"matched_lines_b":[],"ai_explanation":"Bài A và Bài B khác nhau."}""";
    private const string BadLines = """{"risk_level":"high","similarity_percent":91,"matched_lines":[{"from_line":2,"to_line":99}],"matched_lines_b":[],"ai_explanation":"Bài A và Bài B giống nhau."}""";

    [Fact]
    public async Task CheckAsync_RequestWithClassSubmissions_OffersFrequencyTool()
    {
        var fake = new FakeAiProvider().Reply(Valid);
        var request = PairCheckToolsTests.Request() with
        {
            ClassSubmissions = [new SessionSubmission("A.cpp", "int a;"), new SessionSubmission("B.cpp", "int b;")]
        };

        await new AiPairChecker(fake.CreateClient()).CheckAsync(request);

        Assert.Equal(3, fake.Requests[0].RootElement.GetProperty("tools").GetArrayLength());
    }

    [Fact]
    public async Task CheckAsync_ReturnsLogOfEveryAttempt()
    {
        var fake = new FakeAiProvider().Reply(BadLines).Reply(Valid);

        var result = await new AiPairChecker(fake.CreateClient()).CheckAsync(PairCheckToolsTests.Request());

        Assert.True(result.Success);
        Assert.NotNull(result.AttemptLogs);
        Assert.Equal([1, 2], result.AttemptLogs!.Select(a => a.AttemptNo));
        Assert.NotNull(result.AttemptLogs[0].ValidationError);
        Assert.Null(result.AttemptLogs[1].ValidationError);
    }
}
