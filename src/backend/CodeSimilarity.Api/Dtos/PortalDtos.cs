using System.Text.Json.Serialization;

namespace CodeSimilarity.Api.Dtos;

// API cho web Nhóm 1.2 (app/web): /api/v1/portal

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
    [property: JsonPropertyName("last_used_at")] DateTimeOffset? LastUsedAt);

public record CreateKeyRequest(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("project_id")] Guid ProjectId);

public record RenameKeyRequest(
    [property: JsonPropertyName("name")] string? Name);

// secret: khóa đầy đủ, chỉ trả một lần lúc tạo
public record CreatedKeyResponse(
    [property: JsonPropertyName("key")] ApiKeyDto Key,
    [property: JsonPropertyName("secret")] string Secret);
