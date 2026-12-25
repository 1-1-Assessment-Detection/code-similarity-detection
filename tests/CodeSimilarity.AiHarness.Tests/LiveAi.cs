using CodeSimilarity.AIHarness;
using Microsoft.Extensions.Configuration;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>
/// Kết nối AI cho các test gọi AI thật (RUN_AI_TESTS=1). Dùng chung cấu hình với backend:
/// section "AIProvider" (ApiKey, BaseUrl, Model) trong src/backend/appsettings.Development.json.
/// Biến môi trường đè lên file khi cần đổi tạm, ví dụ AIProvider__Model=cx/gpt-6-luna.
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
        var file = Path.Combine(root, "src", "backend", "appsettings.Development.json");
        var config = new ConfigurationBuilder().AddJsonFile(file, optional: true).AddEnvironmentVariables().Build();
        var options = DeepSeekOptions.FromConfiguration(config.GetSection("AIProvider"))
                      ?? throw new InvalidOperationException($"Chưa có AIProvider:ApiKey trong {file} (hoặc biến môi trường AIProvider__ApiKey).");

        // Model qua 9router (nhất là bản web) trả lời chậm hơn gọi thẳng nhà cung cấp nên chờ lâu hơn
        return new LiveAi(new HttpClient { Timeout = TimeSpan.FromSeconds(Math.Max(timeoutSeconds, 300)) }, options);
    }

    public void Dispose() => _http.Dispose();
}
