// Gọi AI: gửi Chat Completions và chuẩn hóa nội dung, usage cùng lỗi API.
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AiV1Experiment;
/// <summary>Định nghĩa việc gửi hai prompt và nhận phản hồi AI, cho phép thay client thật bằng client giả trong test.</summary>
public interface IChatClient
{
    /// <summary>Gửi system prompt và user prompt theo cấu hình AI, trả về nội dung cùng metadata của phản hồi.</summary>
    Task<ChatResult> SendAsync(EnvConfig config, string systemPrompt, string userPrompt);
}

/// <summary>Mang nội dung AI, thống kê token, trạng thái HTTP và lý do kết thúc để lưu và kiểm tra kết quả.</summary>
public sealed record ChatResult(string Text, JsonObject Usage, int HttpStatus, string? FinishReason);

/// <summary>Biểu diễn lỗi API bằng mã an toàn và trạng thái HTTP tùy chọn, tránh đưa body lỗi vào thông báo.</summary>
public sealed class ApiException(string code, int? httpStatus = null) : Exception(code)
{
    public string Code { get; } = code;
    public int? HttpStatus { get; } = httpStatus;
}



/// <summary>Gọi Chat Completions qua HttpClient được truyền vào và chuyển phản hồi API thành kết quả thực nghiệm.</summary>
public sealed class DeepSeekChatClient(HttpClient http) : IChatClient
{
    /// <summary>Tạo HTTP handler không theo redirect để tránh chuyển tiếp yêu cầu chứa khóa sang địa chỉ khác.</summary>
    public static HttpClientHandler CreateHandler() => new() { AllowAutoRedirect = false };

    /// <summary>Gửi yêu cầu JSON có timeout và trích nội dung, usage cùng lý do kết thúc từ lựa chọn đầu tiên.</summary>
    /// <exception cref="ApiException">HTTP không thành công, API báo lỗi hoặc payload phản hồi không hợp lệ.</exception>
    /// <exception cref="HttpRequestException">Không gửi hoặc nhận được yêu cầu HTTP.</exception>
    /// <exception cref="OperationCanceledException">Yêu cầu vượt timeout cấu hình hoặc bị hủy.</exception>
    public async Task<ChatResult> SendAsync(EnvConfig config, string systemPrompt, string userPrompt)
    {
        EnvConfig.ValidateEndpoint(config.Endpoint);
        string body = JsonSerializer.Serialize(new {
            model = config.Model,
            messages = new[] { new { role = "system", content = systemPrompt }, new { role = "user", content = userPrompt } },
            temperature = 0, response_format = new { type = "json_object" }, max_tokens = config.MaxTokens,
            stream = false, thinking = new { type = config.Thinking }
        });
        using var request = new HttpRequestMessage(HttpMethod.Post, config.Endpoint) {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.ApiKey);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(config.TimeoutSeconds));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        int status = (int)response.StatusCode;
        if (!response.IsSuccessStatusCode) throw new ApiException($"http_{status}", status);
        byte[] payload = await response.Content.ReadAsByteArrayAsync(timeout.Token);
        try
        {
            var data = JsonNode.Parse(new UTF8Encoding(false, true).GetString(payload)) as JsonObject ?? throw new JsonException();
            if (data.ContainsKey("error"))
            {
                var error = data["error"] as JsonObject;
                // Một số lỗi hạn mức nằm trong HTTP 200; vẫn cần báo 429 để bộ chạy dừng lượt.
                bool limited = error?["code"]?.ToString() == "429";
                throw new ApiException(limited ? "http_429" : "api_error", limited ? 429 : status);
            }
            var choice = data["choices"]?[0] as JsonObject ?? throw new JsonException();
            var message = choice["message"] as JsonObject ?? throw new JsonException();
            if (!message.ContainsKey("content")) throw new JsonException();
            string text = message["content"] is null ? "" : ResponseValidator.String(message["content"]) ?? throw new JsonException();
            var usage = UsageObject(data["usage"]);
            var details = UsageObject(usage["completion_tokens_details"]);
            var tokens = new JsonObject {
                ["prompt_tokens"] = usage["prompt_tokens"]?.DeepClone(),
                ["completion_tokens"] = usage["completion_tokens"]?.DeepClone(),
                ["reasoning_tokens"] = (usage.ContainsKey("reasoning_tokens") ? usage["reasoning_tokens"] : details?["reasoning_tokens"])?.DeepClone()
            };
            return new(text, tokens, status, ResponseValidator.String(choice["finish_reason"]));
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException or IndexOutOfRangeException)
        {
            throw new ApiException("invalid_api_response", status);
        }
    }

    // Giá trị có nội dung nhưng sai kiểu là lỗi API, không bỏ qua âm thầm.
    static JsonObject UsageObject(JsonNode? node) => node switch
    {
        null => new JsonObject(),
        JsonObject obj => obj,
        JsonArray array when array.Count == 0 => new JsonObject(),
        JsonValue value when value.ToJsonString() is "false" or "0" or "\"\"" => new JsonObject(),
        JsonValue value when value.GetValueKind() == JsonValueKind.Number && value.GetValue<double>() == 0 => new JsonObject(),
        _ => throw new JsonException()
    };
}
