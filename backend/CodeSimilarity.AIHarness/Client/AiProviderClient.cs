using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CodeSimilarity.AIHarness;

/// <summary>
/// Gọi API chat của dịch vụ AI (chuẩn OpenAI-compatible: POST /chat/completions).
/// </summary>
public class AiProviderClient
{
    private readonly HttpClient _http;
    private readonly AiProviderOptions _options;

    public AiProviderClient(HttpClient http, AiProviderOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException("Chưa cấu hình AIProvider:ApiKey.");
        }
        if (http.BaseAddress == null && string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            throw new InvalidOperationException("Chưa cấu hình AIProvider:BaseUrl.");
        }

        _http = http;
        _options = options;
        // Thêm "/" cuối để giữ phần đường dẫn của địa chỉ (vd. ".../v1" của 9router) khi ghép "chat/completions"
        _http.BaseAddress ??= new Uri(options.BaseUrl.TrimEnd('/') + "/");
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
    }

    /// <summary>Số cặp chấm cùng lúc, lấy từ cấu hình AIProvider:Workers.</summary>
    public int Workers => _options.Workers;

    /// <summary>Gọi ngay trước khi gửi: (system prompt, user prompt). Dùng để debug/log.</summary>
    public Action<string, string>? OnRequest { get; set; }

    /// <summary>Gọi khi nhận được nội dung AI trả lời, nguyên văn chưa xử lý.</summary>
    public Action<string>? OnResponse { get; set; }

    /// <summary>Gửi 1 lượt hội thoại và trả về nội dung AI trả lời.</summary>
    /// <param name="jsonOutput">true nếu muốn ép AI trả JSON (prompt phải có chữ "json" và ví dụ định dạng).</param>
    public async Task<string> ChatAsync(string systemPrompt, string userPrompt, bool jsonOutput = false,
        CancellationToken cancellationToken = default)
    {
        OnRequest?.Invoke(systemPrompt, userPrompt);
        var completion = await CompleteAsync([ChatMessage.System(systemPrompt), ChatMessage.User(userPrompt)],
            null, jsonOutput, cancellationToken);
        var content = completion.Message.Content ?? throw new InvalidOperationException("Dịch vụ AI không trả về nội dung.");
        OnResponse?.Invoke(content);
        return content;
    }

    /// <summary>
    /// Gửi cả hội thoại (kể cả các lượt AI gọi tool và kết quả tool) và trả về lượt trả lời tiếp theo của AI.
    /// </summary>
    /// <param name="tools">Các tool AI được phép gọi; null hoặc rỗng = không cho gọi tool.</param>
    /// <param name="jsonOutput">true nếu muốn ép AI trả JSON.</param>
    public async Task<ChatCompletion> CompleteAsync(IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition>? tools = null, bool jsonOutput = false, CancellationToken cancellationToken = default)
    {
        var request = new ChatRequest
        {
            Model = _options.Model,
            Temperature = _options.Temperature,
            ReasoningEffort = _options.ReasoningEffort,
            Messages = messages,
            Tools = tools is { Count: > 0 } ? tools : null,
            ResponseFormat = jsonOutput ? new ResponseFormat("json_object") : null
        };

        for (var retry = 0; ; retry++)
        {
            try { return await SendInTurnAsync(request, cancellationToken); }
            // StatusCode null = đứt kết nối, chưa nhận được câu trả lời
            catch (HttpRequestException ex) when (retry < _options.BusyRetryDelays.Count
                && ex.StatusCode is null or HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
            {
                await Task.Delay(_options.BusyRetryDelays[retry], cancellationToken);
            }
        }
    }

    // Chỉ giữ chỗ trong lúc gửi; đang chờ để gửi lại thì nhường chỗ cho lượt khác
    private async Task<ChatCompletion> SendInTurnAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        var round = await _options.Gate.EnterAsync(cancellationToken);
        var outcome = AiCallOutcome.OtherError;
        try
        {
            var completion = await SendAsync(request, cancellationToken);
            outcome = AiCallOutcome.Ok;
            return completion;
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
        {
            outcome = AiCallOutcome.Busy;
            throw;
        }
        finally
        {
            _options.Gate.Exit(round, outcome);
        }
    }

    private async Task<ChatCompletion> SendAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        // Mọi lời gọi AI đều đi qua đây, nên đo ở đây là đủ (request lỗi hoặc hết giờ vẫn được tính)
        var watch = Stopwatch.StartNew();
        Usage? usage = null;
        try
        {
            using var response = await _http.PostAsJsonAsync("chat/completions", request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException($"Dịch vụ AI trả lỗi {(int)response.StatusCode}: {body}", null, response.StatusCode);
            }

            var result = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
            usage = result?.Usage;
            var message = result?.Choices?.FirstOrDefault()?.Message
                          ?? throw new InvalidOperationException("Dịch vụ AI không trả về nội dung.");
            return new ChatCompletion(message, usage);
        }
        finally
        {
            AiUsageMeter.Record(usage, watch.Elapsed);
        }
    }

    private record ResponseFormat([property: JsonPropertyName("type")] string Type);

    private class ChatRequest
    {
        [JsonPropertyName("model")] public string Model { get; set; } = "";
        [JsonPropertyName("temperature")] public double Temperature { get; set; }
        [JsonPropertyName("messages")] public IReadOnlyList<ChatMessage> Messages { get; set; } = [];

        [JsonPropertyName("reasoning_effort")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ReasoningEffort { get; set; }

        // Chờ một khối JSON; 9router mặc định trả từng mẩu nếu không ghi rõ
        [JsonPropertyName("stream")] public bool Stream => false;

        [JsonPropertyName("tools")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<ToolDefinition>? Tools { get; set; }

        [JsonPropertyName("response_format")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ResponseFormat? ResponseFormat { get; set; }
    }

    private class ChatResponse
    {
        [JsonPropertyName("choices")] public List<Choice>? Choices { get; set; }
        [JsonPropertyName("usage")] public Usage? Usage { get; set; }
    }

    private class Choice
    {
        [JsonPropertyName("message")] public ChatMessage? Message { get; set; }
    }
}

/// <summary>Một lượt trong hội thoại: system, user, assistant (có thể kèm tool_calls) hoặc tool (kết quả tool).</summary>
public sealed class ChatMessage
{
    [JsonPropertyName("role")] public string Role { get; init; } = "";
    [JsonPropertyName("content")] public string? Content { get; init; }

    /// <summary>Phần suy luận của model có chế độ thinking; phải gửi lại nguyên văn trong cùng lượt gọi tool.</summary>
    [JsonPropertyName("reasoning_content")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ReasoningContent { get; init; }

    [JsonPropertyName("tool_calls")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<ToolCall>? ToolCalls { get; init; }

    [JsonPropertyName("tool_call_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ToolCallId { get; init; }

    public static ChatMessage System(string content) => new() { Role = "system", Content = content };
    public static ChatMessage User(string content) => new() { Role = "user", Content = content };
    public static ChatMessage ToolResult(string toolCallId, string content) =>
        new() { Role = "tool", ToolCallId = toolCallId, Content = content };
}

public sealed record ToolCall(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("function")] FunctionCall Function);

/// <param name="Arguments">Tham số dạng chuỗi JSON do AI sinh ra, có thể hỏng.</param>
public sealed record FunctionCall(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("arguments")] string Arguments);

/// <summary>Khai báo một tool cho AI (dạng "function" của chuẩn OpenAI).</summary>
public sealed record ToolDefinition(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("function")] FunctionDefinition Function)
{
    /// <param name="parametersJsonSchema">JSON Schema của tham số, ví dụ {"type":"object","properties":{}}.</param>
    public static ToolDefinition Create(string name, string description, string parametersJsonSchema) =>
        new("function", new FunctionDefinition(name, description, JsonDocument.Parse(parametersJsonSchema).RootElement.Clone()));
}

public sealed record FunctionDefinition(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("parameters")] JsonElement Parameters);

/// <param name="PromptCacheHitTokens">Phần token đầu vào dịch vụ AI lấy từ bộ đệm (tính giá rẻ hơn), đã nằm trong PromptTokens.</param>
public sealed record Usage(
    [property: JsonPropertyName("prompt_tokens")] int PromptTokens,
    [property: JsonPropertyName("completion_tokens")] int CompletionTokens,
    [property: JsonPropertyName("prompt_cache_hit_tokens")] int PromptCacheHitTokens = 0,
    [property: JsonPropertyName("prompt_tokens_details")] PromptTokensDetails? PromptTokensDetails = null)
{
    /// <summary>Số token lấy từ bộ đệm, đọc được cả kiểu DeepSeek lẫn kiểu OpenAI.</summary>
    [JsonIgnore] public int CacheHitTokens => PromptTokensDetails?.CachedTokens ?? PromptCacheHitTokens;
}

/// <summary>Chi tiết token đầu vào theo chuẩn OpenAI.</summary>
public sealed record PromptTokensDetails([property: JsonPropertyName("cached_tokens")] int? CachedTokens = null);

/// <param name="Usage">Số token của lượt gọi này, null nếu API không trả.</param>
public sealed record ChatCompletion(ChatMessage Message, Usage? Usage);
