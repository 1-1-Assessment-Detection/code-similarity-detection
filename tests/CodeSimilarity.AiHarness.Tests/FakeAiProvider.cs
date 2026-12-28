using System.Net;
using System.Text;
using System.Text.Json;
using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>Giả lập API dịch vụ AI: trả lần lượt các câu trả lời dựng sẵn và lưu lại body các request đã gửi.</summary>
public sealed class FakeAiProvider : HttpMessageHandler
{
    private readonly Queue<Func<HttpResponseMessage>> _responses = new();
    public List<JsonDocument> Requests { get; } = [];
    public List<Uri> Urls { get; } = [];

    /// <summary>Mặc định không gửi lại khi bận, để test không phải chờ.</summary>
    public IReadOnlyList<TimeSpan> BusyRetryDelays { get; init; } = [];

    /// <summary>null thì để nguyên mặc định của AiProviderOptions.</summary>
    public string? ReasoningEffort { get; init; }

    public AiProviderClient CreateClient(string? baseUrl = null)
    {
        var options = new AiProviderOptions { ApiKey = "test-key", BaseUrl = "https://ai.test/v1", Model = "test-model", BusyRetryDelays = BusyRetryDelays };
        if (baseUrl != null) options.BaseUrl = baseUrl;
        if (ReasoningEffort != null) options.ReasoningEffort = ReasoningEffort;
        return new(new HttpClient(this), options);
    }

    /// <summary>AI trả lời bằng nội dung chữ.</summary>
    public FakeAiProvider Reply(string content, int promptTokens = 10, int completionTokens = 5, int cacheHitTokens = 0) =>
        Enqueue(new { role = "assistant", content }, promptTokens, completionTokens, cacheHitTokens);

    /// <summary>AI yêu cầu gọi một tool.</summary>
    public FakeAiProvider CallTool(string id, string name, string arguments = "{}", int promptTokens = 10, int completionTokens = 5,
        int cacheHitTokens = 0) =>
        Enqueue(new
        {
            role = "assistant",
            content = "",
            tool_calls = new[] { new { id, type = "function", function = new { name, arguments } } }
        }, promptTokens, completionTokens, cacheHitTokens);

    public FakeAiProvider Fail(HttpStatusCode status, string body = "{\"error\":\"boom\"}")
    {
        _responses.Enqueue(() => Response(status, body));
        return this;
    }

    /// <summary>Đứt kết nối trước khi có câu trả lời.</summary>
    public FakeAiProvider Disconnect()
    {
        _responses.Enqueue(() => throw new HttpRequestException("An error occurred while sending the request.", new IOException("đứt mạng")));
        return this;
    }

    /// <summary>Đứt kết nối khi câu trả lời mới về được một phần.</summary>
    public FakeAiProvider DisconnectWhileReplying()
    {
        _responses.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new BrokenContent() });
        return this;
    }

    private sealed class BrokenContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => throw new IOException("đứt mạng");
        protected override bool TryComputeLength(out long length) { length = 0; return false; }
    }

    private static HttpResponseMessage Response(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private FakeAiProvider Enqueue(object message, int promptTokens, int completionTokens, int cacheHitTokens)
    {
        var body = JsonSerializer.Serialize(new
        {
            choices = new[] { new { message } },
            usage = new { prompt_tokens = promptTokens, completion_tokens = completionTokens, prompt_cache_hit_tokens = cacheHitTokens }
        });
        _responses.Enqueue(() => Response(HttpStatusCode.OK, body));
        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Urls.Add(request.RequestUri!);
        Requests.Add(JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct)));
        if (_responses.Count == 0) throw new InvalidOperationException("FakeAiProvider hết câu trả lời dựng sẵn.");
        return _responses.Dequeue()();
    }
}
