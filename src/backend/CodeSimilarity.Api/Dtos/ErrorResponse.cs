using System.Text.Json.Serialization;

namespace CodeSimilarity.Api.Dtos;

// Body lỗi chung cho các mã 4xx/5xx (hợp đồng chưa quy định, có thể chỉnh lại)
public record ErrorResponse(
    [property: JsonPropertyName("error")] string Error,
    [property: JsonPropertyName("message")] string Message);
