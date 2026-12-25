using System.Text.Json.Serialization;

namespace CodeSimilarity.Api.Dtos;

public record RegisterRequest(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("password")] string Password);

public record EmailPasswordRequest(
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("password")] string Password);

public record VerifyEmailRequest(
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("password")] string Password);

public record ForgotPasswordRequest(
    [property: JsonPropertyName("email")] string Email);

public record ResetPasswordRequest(
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("new_password")] string NewPassword);

public record GoogleLoginRequest(
    [property: JsonPropertyName("id_token")] string IdToken);

public record UserDto(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("email")] string Email);

public record SessionResponse(
    [property: JsonPropertyName("user")] UserDto? User);

public record AuthConfigResponse(
    [property: JsonPropertyName("google_client_id")] string? GoogleClientId);

public record MessageResponse(
    [property: JsonPropertyName("message")] string Message);
