using System.Net;
using System.Text.Json.Nodes;
using AiV1Experiment;
using Xunit;

namespace AiV1Experiment.Tests;

/// <summary>Kiểm tra request, usage và lỗi API bằng HTTP handler giả, không gọi mạng.</summary>
public class ChatClientTests
{
    /// <summary>Thay việc gửi HTTP bằng hàm giả để kiểm tra request và cung cấp response cục bộ.</summary>
    sealed class FakeHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }

    /// <summary>Kiểm tra payload và việc lấy reasoning token từ usage lồng nhau.</summary>
    // Kịch bản: Kiểm tra payload và việc lấy reasoning token từ usage lồng nhau.
    [Fact]
    public async Task RequestBodyAndUsageAreCompatible()
    {
        using var http = new HttpClient(new FakeHandler(async request => {
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
            Assert.Equal(RunnerTests.Config.ApiKey, request.Headers.Authorization.Parameter);
            Assert.Equal(HttpMethod.Post, request.Method);
            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!;
            var expected = JsonNode.Parse("""
                {"model":"fake/model","messages":[{"role":"system","content":"JSON system"},{"role":"user","content":"user"}],"temperature":0,"response_format":{"type":"json_object"},"max_tokens":4096,"stream":false,"thinking":{"type":"disabled"}}
                """);
            Assert.True(JsonNode.DeepEquals(expected, body));
            var payload = new JsonObject {
                ["choices"] = new JsonArray(new JsonObject { ["message"] = new JsonObject { ["content"] = ValidatorTests.Valid }, ["finish_reason"] = "length" }),
                ["usage"] = new JsonObject { ["prompt_tokens"] = 11, ["completion_tokens"] = 7, ["completion_tokens_details"] = new JsonObject { ["reasoning_tokens"] = 3 } }
            };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(payload.ToJsonString()) };
        }));
        var result = await new DeepSeekChatClient(http).SendAsync(RunnerTests.Config, "JSON system", "user");
        Assert.Equal(ValidatorTests.Valid, result.Text);
        Assert.Equal(3, result.Usage["reasoning_tokens"]!.GetValue<int>());
        Assert.Equal(200, result.HttpStatus);
        Assert.Equal("length", result.FinishReason);
    }

    /// <summary>Kiểm tra lỗi HTTP không lộ body chứa khóa giả.</summary>
    // Kịch bản: Kiểm tra lỗi HTTP không lộ body chứa khóa giả.
    [Theory]
    [InlineData(429, "http_429")]
    [InlineData(500, "http_500")]
    [InlineData(302, "http_302")]
    public async Task HttpErrorsDoNotIncludeBody(int status, string code)
    {
        using var http = new HttpClient(new FakeHandler(_ => Task.FromResult(new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(RunnerTests.Config.ApiKey) })));
        var error = await Assert.ThrowsAsync<ApiException>(() => new DeepSeekChatClient(http).SendAsync(RunnerTests.Config, "JSON", "user"));
        Assert.Equal(code, error.Code);
        Assert.Equal(status, error.HttpStatus);
        Assert.DoesNotContain(RunnerTests.Config.ApiKey, error.Message);
    }

    /// <summary>Kiểm tra lỗi trong HTTP 200 và payload sai kiểu được chuyển thành mã an toàn.</summary>
    // Kịch bản: Kiểm tra lỗi trong HTTP 200 và payload sai kiểu được chuyển thành mã an toàn.
    [Theory]
    [InlineData("{\"error\":{\"code\":429,\"message\":\"TEST_SECRET_123\"}}", "http_429", 429)]
    [InlineData("{\"error\":{\"code\":\"429\"}}", "http_429", 429)]
    [InlineData("{\"error\":{\"code\":500}}", "api_error", 200)]
    [InlineData("{\"choices\":[]}", "invalid_api_response", 200)]
    [InlineData("{broken", "invalid_api_response", 200)]
    [InlineData("{\"choices\":[{\"message\":{\"content\":\"ok\"}}],\"usage\":[1]}", "invalid_api_response", 200)]
    [InlineData("{\"choices\":[{\"message\":{\"content\":\"ok\"}}],\"usage\":{\"completion_tokens_details\":[1]}}", "invalid_api_response", 200)]
    public async Task ApiErrorsAreSanitized(string payload, string code, int status)
    {
        using var http = new HttpClient(new FakeHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(payload) })));
        var error = await Assert.ThrowsAsync<ApiException>(() => new DeepSeekChatClient(http).SendAsync(RunnerTests.Config, "JSON", "user"));
        Assert.Equal(code, error.Code);
        Assert.Equal(status, error.HttpStatus);
        Assert.DoesNotContain(RunnerTests.Config.ApiKey, error.Message);
    }

    /// <summary>Kiểm tra JSON quá sâu bị từ chối và content null thành phản hồi rỗng.</summary>
    // Kịch bản: Kiểm tra JSON quá sâu bị từ chối và content null thành phản hồi rỗng.
    [Fact]
    public async Task DeepJsonRejectedAndNullContentBecomesEmpty()
    {
        string payload = new string('[', 2000) + "0" + new string(']', 2000);
        using var http = new HttpClient(new FakeHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(payload) })));
        var client = new DeepSeekChatClient(http);
        Assert.Equal("invalid_api_response", (await Assert.ThrowsAsync<ApiException>(() => client.SendAsync(RunnerTests.Config, "JSON", "user"))).Code);
        payload = "{\"choices\":[{\"message\":{\"content\":null}}]}";
        Assert.Equal("", (await client.SendAsync(RunnerTests.Config, "JSON", "user")).Text);
    }

    /// <summary>Kiểm tra byte UTF-8 hỏng được báo là lỗi phản hồi API.</summary>
    // Kịch bản: Kiểm tra byte UTF-8 hỏng được báo là lỗi phản hồi API.
    [Fact]
    public async Task InvalidUtf8IsAnApiResponseError()
    {
        var payload = System.Text.Encoding.UTF8.GetBytes("{\"choices\":[{\"message\":{\"content\":\"x\"}}]}");
        payload[Array.IndexOf(payload, (byte)'x')] = 0xff;
        using var http = new HttpClient(new FakeHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new ByteArrayContent(payload)
        })));
        var error = await Assert.ThrowsAsync<ApiException>(() => new DeepSeekChatClient(http).SendAsync(RunnerTests.Config, "JSON", "user"));
        Assert.Equal("invalid_api_response", error.Code);
        Assert.Equal(200, error.HttpStatus);
    }
}
