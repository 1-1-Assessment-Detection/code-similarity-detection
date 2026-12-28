using System.Text.Json;
using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

public class AiProviderClientTests
{
    private static readonly ToolDefinition Tool = ToolDefinition.Create("xem_doan_giong", "Xem đoạn giống",
        """{"type":"object","properties":{}}""");

    [Fact]
    public async Task CompleteAsync_SendsToolsAndJsonFormat_AndReadsToolCallsAndUsage()
    {
        var fake = new FakeAiProvider().CallTool("call_1", "xem_doan_giong", "{}", promptTokens: 120, completionTokens: 7);
        var client = fake.CreateClient();

        var completion = await client.CompleteAsync([ChatMessage.System("sys"), ChatMessage.User("user")], [Tool], jsonOutput: true);

        var sent = fake.Requests.Single().RootElement;
        Assert.Equal("test-model", sent.GetProperty("model").GetString());
        Assert.Equal("json_object", sent.GetProperty("response_format").GetProperty("type").GetString());
        var tool = sent.GetProperty("tools")[0];
        Assert.Equal("function", tool.GetProperty("type").GetString());
        Assert.Equal("xem_doan_giong", tool.GetProperty("function").GetProperty("name").GetString());
        Assert.Equal("object", tool.GetProperty("function").GetProperty("parameters").GetProperty("type").GetString());

        var call = Assert.Single(completion.Message.ToolCalls!);
        Assert.Equal("call_1", call.Id);
        Assert.Equal("xem_doan_giong", call.Function.Name);
        Assert.Equal(120, completion.Usage!.PromptTokens);
        Assert.Equal(7, completion.Usage.CompletionTokens);
    }

    [Fact]
    public async Task CompleteAsync_WithoutTools_OmitsToolsAndResponseFormat()
    {
        var fake = new FakeAiProvider().Reply("ok");
        await fake.CreateClient().CompleteAsync([ChatMessage.User("hi")]);

        var sent = fake.Requests.Single().RootElement;
        Assert.False(sent.TryGetProperty("tools", out _));
        Assert.False(sent.TryGetProperty("response_format", out _));
    }

    [Fact]
    public async Task CompleteAsync_SendsBackAssistantToolCallsAndToolResults()
    {
        var fake = new FakeAiProvider().CallTool("call_1", "xem_doan_giong").Reply("done");
        var client = fake.CreateClient();
        var messages = new List<ChatMessage> { ChatMessage.User("hi") };

        var first = await client.CompleteAsync(messages, [Tool]);
        messages.Add(first.Message);
        messages.Add(ChatMessage.ToolResult("call_1", "kết quả"));
        await client.CompleteAsync(messages, [Tool]);

        var history = fake.Requests[1].RootElement.GetProperty("messages");
        Assert.Equal("assistant", history[1].GetProperty("role").GetString());
        Assert.Equal("call_1", history[1].GetProperty("tool_calls")[0].GetProperty("id").GetString());
        Assert.Equal("tool", history[2].GetProperty("role").GetString());
        Assert.Equal("call_1", history[2].GetProperty("tool_call_id").GetString());
        Assert.Equal("kết quả", history[2].GetProperty("content").GetString());
        Assert.False(history[0].TryGetProperty("tool_calls", out _));
    }

    [Fact]
    public async Task ChatAsync_StillReturnsContent()
    {
        var fake = new FakeAiProvider().Reply("""{"status":"not_found"}""");
        var content = await fake.CreateClient().ChatAsync("sys", "user", jsonOutput: true);

        Assert.Equal("""{"status":"not_found"}""", content);
        var sent = fake.Requests.Single().RootElement;
        Assert.Equal("system", sent.GetProperty("messages")[0].GetProperty("role").GetString());
        Assert.Equal(JsonValueKind.Undefined, sent.TryGetProperty("tools", out var t) ? t.ValueKind : JsonValueKind.Undefined);
    }

    [Fact]
    public async Task CompleteAsync_HttpError_Throws()
    {
        var fake = new FakeAiProvider().Fail(System.Net.HttpStatusCode.InternalServerError);
        await Assert.ThrowsAsync<HttpRequestException>(() => fake.CreateClient().CompleteAsync([ChatMessage.User("hi")]));
    }

    // Nhiều worker cùng gọi: 9router báo bận thì chờ rồi gửi lại, không bỏ luôn cặp đang chấm
    [Theory]
    [InlineData(System.Net.HttpStatusCode.TooManyRequests)]
    [InlineData(System.Net.HttpStatusCode.ServiceUnavailable)]
    public async Task CompleteAsync_WhenBusy_WaitsAndSendsAgain(System.Net.HttpStatusCode busy)
    {
        var fake = new FakeAiProvider { BusyRetryDelays = [TimeSpan.Zero, TimeSpan.Zero] }.Fail(busy).Fail(busy).Reply("ok");
        using var meter = AiUsageMeter.Start();

        var completion = await fake.CreateClient().CompleteAsync([ChatMessage.User("hi")]);

        Assert.Equal("ok", completion.Message.Content);
        Assert.Equal(3, meter.Summary.RequestCount);
    }

    [Fact]
    public async Task CompleteAsync_WhenConnectionDrops_WaitsAndSendsAgain()
    {
        var fake = new FakeAiProvider { BusyRetryDelays = [TimeSpan.Zero, TimeSpan.Zero] }.Disconnect().DisconnectWhileReplying().Reply("ok");
        using var meter = AiUsageMeter.Start();

        var completion = await fake.CreateClient().CompleteAsync([ChatMessage.User("hi")]);

        Assert.Equal("ok", completion.Message.Content);
        Assert.Equal(3, meter.Summary.RequestCount);
    }

    [Fact]
    public async Task CompleteAsync_StillDisconnectedAfterAllRetries_Throws()
    {
        var fake = new FakeAiProvider { BusyRetryDelays = [TimeSpan.Zero] }.Disconnect().Disconnect();

        await Assert.ThrowsAsync<HttpRequestException>(() => fake.CreateClient().CompleteAsync([ChatMessage.User("hi")]));

        Assert.Equal(2, fake.Requests.Count);
    }

    [Fact]
    public async Task CompleteAsync_StillBusyAfterAllRetries_Throws()
    {
        var fake = new FakeAiProvider { BusyRetryDelays = [TimeSpan.Zero] }
            .Fail(System.Net.HttpStatusCode.TooManyRequests).Fail(System.Net.HttpStatusCode.TooManyRequests);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => fake.CreateClient().CompleteAsync([ChatMessage.User("hi")]));

        Assert.Contains("429", error.Message);
        Assert.Equal(2, fake.Requests.Count);
    }

    [Fact]
    public async Task CompleteAsync_OtherErrors_AreNotSentAgain()
    {
        var fake = new FakeAiProvider { BusyRetryDelays = [TimeSpan.Zero] }.Fail(System.Net.HttpStatusCode.Unauthorized).Reply("ok");

        await Assert.ThrowsAsync<HttpRequestException>(() => fake.CreateClient().CompleteAsync([ChatMessage.User("hi")]));

        Assert.Single(fake.Requests);
    }

    // 9router (và các dịch vụ chuẩn OpenAI khác) nhận ở "<địa chỉ>/v1/chat/completions"
    [Theory]
    [InlineData(null, "https://ai.test/v1/chat/completions")]
    [InlineData("https://router.example/v1", "https://router.example/v1/chat/completions")]
    [InlineData("https://router.example/v1/", "https://router.example/v1/chat/completions")]
    public async Task CompleteAsync_KeepsPathOfBaseUrl(string? baseUrl, string expected)
    {
        var fake = new FakeAiProvider().Reply("ok");
        await fake.CreateClient(baseUrl).CompleteAsync([ChatMessage.User("hi")]);

        Assert.Equal(expected, fake.Urls.Single().ToString());
    }

    [Fact]
    public async Task CompleteAsync_SendsConfiguredReasoningEffort()
    {
        var fake = new FakeAiProvider { ReasoningEffort = "medium" }.Reply("ok");
        await fake.CreateClient().CompleteAsync([ChatMessage.User("hi")]);

        Assert.Equal("medium", fake.Requests.Single().RootElement.GetProperty("reasoning_effort").GetString());
    }

    // Không cấu hình thì model dùng mức mặc định của nó; gửi giá trị rỗng có thể bị dịch vụ từ chối
    [Fact]
    public async Task CompleteAsync_WithoutReasoningEffort_DoesNotSendTheField()
    {
        var fake = new FakeAiProvider().Reply("ok");
        await fake.CreateClient().CompleteAsync([ChatMessage.User("hi")]);

        Assert.False(fake.Requests.Single().RootElement.TryGetProperty("reasoning_effort", out _));
    }

    // 9router mặc định trả từng mẩu nếu không ghi "stream": false, còn client chờ một khối JSON
    [Fact]
    public async Task CompleteAsync_AsksForSingleResponse()
    {
        var fake = new FakeAiProvider().Reply("ok");
        await fake.CreateClient().CompleteAsync([ChatMessage.User("hi")]);

        Assert.False(fake.Requests.Single().RootElement.GetProperty("stream").GetBoolean());
    }

    // Không còn địa chỉ ghi sẵn trong code: thiếu địa chỉ thì báo ngay khi tạo client
    [Fact]
    public void MissingBaseUrl_Throws()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            new AiProviderClient(new HttpClient(), new AiProviderOptions { ApiKey = "k", Model = "m" }));
        Assert.Contains("AIProvider:BaseUrl", error.Message);
    }
}
