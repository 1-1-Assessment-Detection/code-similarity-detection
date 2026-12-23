using System.Net;
using System.Text;
using System.Text.Json;
using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>Giả lập API DeepSeek: trả lần lượt các câu trả lời dựng sẵn và lưu lại body các request đã gửi.</summary>
public sealed class FakeDeepSeek : HttpMessageHandler
{
    private readonly Queue<(HttpStatusCode Status, string Body)> _responses = new();
    public List<JsonDocument> Requests { get; } = [];
    public List<Uri> Urls { get; } = [];

    public DeepSeekClient CreateClient(string? baseUrl = null)
    {
        var options = new DeepSeekOptions { ApiKey = "test-key", BaseUrl = "https://ai.test/v1", Model = "test-model" };
        if (baseUrl != null) options.BaseUrl = baseUrl;
        return new(new HttpClient(this), options);
    }

    /// <summary>AI trả lời bằng nội dung chữ.</summary>
    public FakeDeepSeek Reply(string content, int promptTokens = 10, int completionTokens = 5, int cacheHitTokens = 0) =>
        Enqueue(new { role = "assistant", content }, promptTokens, completionTokens, cacheHitTokens);

    /// <summary>AI yêu cầu gọi một tool.</summary>
    public FakeDeepSeek CallTool(string id, string name, string arguments = "{}", int promptTokens = 10, int completionTokens = 5,
        int cacheHitTokens = 0) =>
        Enqueue(new
        {
            role = "assistant",
            content = "",
            tool_calls = new[] { new { id, type = "function", function = new { name, arguments } } }
        }, promptTokens, completionTokens, cacheHitTokens);

    public FakeDeepSeek Fail(HttpStatusCode status, string body = "{\"error\":\"boom\"}")
    {
        _responses.Enqueue((status, body));
        return this;
    }

    private FakeDeepSeek Enqueue(object message, int promptTokens, int completionTokens, int cacheHitTokens)
    {
        var body = JsonSerializer.Serialize(new
        {
            choices = new[] { new { message } },
            usage = new { prompt_tokens = promptTokens, completion_tokens = completionTokens, prompt_cache_hit_tokens = cacheHitTokens }
        });
        _responses.Enqueue((HttpStatusCode.OK, body));
        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Urls.Add(request.RequestUri!);
        Requests.Add(JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct)));
        if (_responses.Count == 0) throw new InvalidOperationException("FakeDeepSeek hết câu trả lời dựng sẵn.");
        var (status, body) = _responses.Dequeue();
        return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
