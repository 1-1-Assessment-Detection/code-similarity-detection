using System.Text;
using System.Text.Json.Nodes;
using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>
/// Kết nối AI cho các test gọi AI thật (RUN_AI_TESTS=1). Test chạy qua 9router, sản phẩm thật dùng DeepSeek:
/// có ROUTER_API_KEY (biến môi trường hoặc .env.local) thì gọi 9router với ROUTER_MODEL (mặc định deepseek-web/deepseek-v4-flash,
/// địa chỉ ROUTER_URL mặc định http://127.0.0.1:20128); không có thì gọi thẳng DeepSeek bằng AI_API_KEY / AI_MODEL.
/// </summary>
internal sealed class LiveAi : IDisposable
{
    private readonly HttpClient _http;

    public DeepSeekOptions Options { get; }
    public DeepSeekClient Client { get; }

    private LiveAi(HttpClient http, DeepSeekOptions options)
    {
        _http = http;
        Options = options;
        Client = new DeepSeekClient(http, options);
    }

    public static LiveAi Connect(string root, int timeoutSeconds = 180)
    {
        string? Setting(string name) => Layer1AiPipelineToolsTests.Setting(root, name);

        if (Setting("ROUTER_API_KEY") is { } routerKey)
        {
            var url = Setting("ROUTER_URL") ?? "http://127.0.0.1:20128";
            // Model qua 9router (nhất là bản web) trả lời chậm hơn DeepSeek gốc nên chờ lâu hơn
            var http = new HttpClient(new V1Path { InnerHandler = new HttpClientHandler() })
            {
                BaseAddress = new Uri(url),
                Timeout = TimeSpan.FromSeconds(Math.Max(timeoutSeconds, 300))
            };
            return new LiveAi(http, new DeepSeekOptions
            {
                ApiKey = routerKey, BaseUrl = url, Model = Setting("ROUTER_MODEL") ?? "deepseek-web/deepseek-v4-flash"
            });
        }

        var options = new DeepSeekOptions
        {
            ApiKey = Setting("AI_API_KEY")
                     ?? throw new InvalidOperationException("Thiếu ROUTER_API_KEY (9router) hoặc AI_API_KEY (DeepSeek) trong biến môi trường hoặc .env.local.")
        };
        if (Setting("AI_MODEL") is { } model) options.Model = model;
        return new LiveAi(new HttpClient { Timeout = TimeSpan.FromSeconds(timeoutSeconds) }, options);
    }

    public void Dispose() => _http.Dispose();

    // DeepSeekClient gọi "/chat/completions"; 9router nhận ở "/v1/chat/completions".
    // 9router mặc định trả từng mẩu (stream) nếu không ghi "stream": false, còn DeepSeekClient chờ một khối JSON.
    private sealed class V1Path : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri is { } uri && !uri.AbsolutePath.StartsWith("/v1/"))
                request.RequestUri = new UriBuilder(uri) { Path = "/v1" + uri.AbsolutePath }.Uri;
            if (request.Content != null
                && JsonNode.Parse(await request.Content.ReadAsStringAsync(cancellationToken)) is JsonObject body
                && !body.ContainsKey("stream"))
            {
                body["stream"] = false;
                request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
            }
            return await base.SendAsync(request, cancellationToken);
        }
    }
}
