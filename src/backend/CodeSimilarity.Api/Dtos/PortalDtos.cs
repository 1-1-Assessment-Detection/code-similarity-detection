using System.Text.Json.Serialization;

namespace CodeSimilarity.Api.Dtos;

// API cho khu vực API của Nhóm 1.2 (web giảng viên, #/developer): /api/v1/portal

public record ProjectDto(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("name")] string Name);

// Không bao giờ chứa khóa gốc; masked_key dạng csd-7f3a•••••9c2e
public record ApiKeyDto(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("project")] ProjectDto Project,
    [property: JsonPropertyName("public_id")] string PublicId,
    [property: JsonPropertyName("masked_key")] string MaskedKey,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("last_used_at")] DateTimeOffset? LastUsedAt,
    [property: JsonPropertyName("revoked_at")] DateTimeOffset? RevokedAt);

public record CreateKeyRequest(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("project_id")] Guid ProjectId);

public record RenameKeyRequest(
    [property: JsonPropertyName("name")] string? Name);

// secret: khóa đầy đủ, chỉ trả một lần lúc tạo
public record CreatedKeyResponse(
    [property: JsonPropertyName("key")] ApiKeyDto Key,
    [property: JsonPropertyName("secret")] string Secret);

// GET /api/v1/portal/usage. Mốc thời gian theo giờ Việt Nam (UTC+7); khóa cấu hình cũ có id "legacy".
public record UsageResponse(
    [property: JsonPropertyName("range")] string Range,
    [property: JsonPropertyName("bucket")] string Bucket,                       // hour | day
    [property: JsonPropertyName("totals")] UsageTotals Totals,
    [property: JsonPropertyName("keys")] List<UsageKeyDto> Keys,
    [property: JsonPropertyName("series")] List<UsageBucketDto> Series,
    [property: JsonPropertyName("endpoints")] List<EndpointUsageDto> Endpoints);

public record UsageTotals(
    [property: JsonPropertyName("requests")] int Requests,
    [property: JsonPropertyName("submissions_processed")] int SubmissionsProcessed,
    [property: JsonPropertyName("ai_tokens")] long AiTokens);

public record UsageKeyDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("revoked")] bool Revoked);

// start dạng 2026-12-24T06:00:00+07:00; by_key: id khóa -> số request; by_endpoint: endpoint -> số request;
// tokens_by_key: id khóa -> token AI của các lượt quét tạo trong mốc này
public record UsageBucketDto(
    [property: JsonPropertyName("start")] string Start,
    [property: JsonPropertyName("by_key")] Dictionary<string, int> ByKey,
    [property: JsonPropertyName("by_endpoint")] Dictionary<string, int> ByEndpoint,
    [property: JsonPropertyName("tokens_by_key")] Dictionary<string, long> TokensByKey);

// GET /api/v1/portal/requests: từng lượt gọi, mới nhất trước. next: truyền lại vào before để lấy trang sau, null = hết
public record RequestLogResponse(
    [property: JsonPropertyName("items")] List<RequestLogDto> Items,
    [property: JsonPropertyName("next")] long? Next);

public record RequestLogDto(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("key_name")] string KeyName,
    [property: JsonPropertyName("endpoint")] string Endpoint,
    [property: JsonPropertyName("status_code")] int StatusCode,
    // Token AI của lượt quét do lượt gọi này tạo; null = không tạo lượt quét, chưa xong hoặc không đo được
    [property: JsonPropertyName("ai_tokens")] long? AiTokens);

// succeeded = mã 2xx, failed = còn lại
public record EndpointUsageDto(
    [property: JsonPropertyName("endpoint")] string Endpoint,
    [property: JsonPropertyName("requests")] int Requests,
    [property: JsonPropertyName("succeeded")] int Succeeded,
    [property: JsonPropertyName("failed")] int Failed);
