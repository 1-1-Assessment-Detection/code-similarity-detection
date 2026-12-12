using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CodeSimilarity.AIHarness;

/// <summary>
/// Gọi API chat của DeepSeek (chuẩn OpenAI-compatible: POST /chat/completions).
/// </summary>
public class DeepSeekClient
{
    private readonly HttpClient _http;
    private readonly DeepSeekOptions _options;

    public DeepSeekClient(HttpClient http, DeepSeekOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException("Chưa cấu hình AIProvider:DEEPSEEK-API-KEY.");
        }

        _http = http;
        _options = options;
        _http.BaseAddress ??= new Uri(options.BaseUrl);
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
    }

    /// <summary>Gọi ngay trước khi gửi: (system prompt, user prompt). Dùng để debug/log.</summary>
    public Action<string, string>? OnRequest { get; set; }

    /// <summary>Gọi khi nhận được nội dung AI trả lời, nguyên văn chưa xử lý.</summary>
    public Action<string>? OnResponse { get; set; }

    /// <summary>Gửi 1 lượt hội thoại và trả về nội dung AI trả lời.</summary>
    /// <param name="jsonOutput">true nếu muốn ép AI trả JSON (prompt phải có chữ "json" và ví dụ định dạng).</param>
    public async Task<string> ChatAsync(string systemPrompt, string userPrompt, bool jsonOutput = false,
        CancellationToken cancellationToken = default)
    {
        var request = new ChatRequest
        {
            Model = _options.Model,
            Temperature = _options.Temperature,
            Messages =
            [
                new ChatMessage("system", systemPrompt),
                new ChatMessage("user", userPrompt)
            ],
            ResponseFormat = jsonOutput ? new ResponseFormat("json_object") : null
        };

        OnRequest?.Invoke(systemPrompt, userPrompt);

        using var response = await _http.PostAsJsonAsync("/chat/completions", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException($"DeepSeek trả lỗi {(int)response.StatusCode}: {body}");
        }

        var result = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
        var content = result?.Choices?.FirstOrDefault()?.Message?.Content
                      ?? throw new InvalidOperationException("DeepSeek không trả về nội dung.");
        OnResponse?.Invoke(content);
        return content;
    }

    private record ChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string? Content);

    private record ResponseFormat([property: JsonPropertyName("type")] string Type);

    private class ChatRequest
    {
        [JsonPropertyName("model")] public string Model { get; set; } = "";
        [JsonPropertyName("temperature")] public double Temperature { get; set; }
        [JsonPropertyName("messages")] public List<ChatMessage> Messages { get; set; } = [];
        [JsonPropertyName("response_format")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ResponseFormat? ResponseFormat { get; set; }
    }

    private class ChatResponse
    {
        [JsonPropertyName("choices")] public List<Choice>? Choices { get; set; }
    }

    private class Choice
    {
        [JsonPropertyName("message")] public ChatMessage? Message { get; set; }
    }
}
