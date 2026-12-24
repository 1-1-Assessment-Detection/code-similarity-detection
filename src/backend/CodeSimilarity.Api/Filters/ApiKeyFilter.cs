using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Dtos;
using CodeSimilarity.Api.Services.Portal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Filters;

// Xác thực header X-API-Key: khớp khóa cấu hình CSD-API-KEY:Key, hoặc (chỉ ở controller gắn [AcceptIssuedApiKeys])
// khóa còn hiệu lực trong bảng api_keys. Sai/thiếu -> 401.
// Là resource filter: chạy trước bước đọc body/gán tham số, nên khóa sai bị từ chối trước khi server đọc body lớn.
// Qua cổng thì HttpContext.Items[KeyIdItem] = id khóa trong DB (null = khóa cấu hình).
public class ApiKeyFilter(IConfiguration config, AppDbContext db) : IAsyncResourceFilter
{
    public const string KeyIdItem = "api_key_id";

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var expected = config["CSD-API-KEY:Key"];
        var provided = context.HttpContext.Request.Headers["X-API-Key"].ToString();

        if (!string.IsNullOrEmpty(expected)
            && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(expected),
                System.Text.Encoding.UTF8.GetBytes(provided)))
        {
            context.HttpContext.Items[KeyIdItem] = null;
            await next();
            return;
        }

        // Khóa trong DB (phát cho Nhóm 1.2) chỉ dùng ở controller gắn [AcceptIssuedApiKeys]; API của web giảng viên chỉ nhận khóa cấu hình
        var acceptsIssued = context.ActionDescriptor.EndpointMetadata.OfType<AcceptIssuedApiKeysAttribute>().Any();
        if (acceptsIssued && provided.StartsWith(ApiKeys.SecretPrefix, StringComparison.Ordinal))
        {
            var hash = ApiKeys.Hash(provided);
            var keyId = await db.ApiKeys.Where(k => k.KeyHash == hash && k.RevokedAt == null)
                .Select(k => (Guid?)k.Id).FirstOrDefaultAsync(context.HttpContext.RequestAborted);
            if (keyId != null)
            {
                context.HttpContext.Items[KeyIdItem] = keyId;
                await next();
                return;
            }
        }

        context.Result = new ObjectResult(new ErrorResponse("unauthorized", "Thiếu hoặc sai API key."))
        {
            StatusCode = StatusCodes.Status401Unauthorized
        };
    }
}

/// <summary>Cho phép khóa API trong DB (ngoài khóa cấu hình) qua <see cref="ApiKeyFilter"/>.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AcceptIssuedApiKeysAttribute : Attribute;

public static class ApiKeyHttpContextExtensions
{
    /// <summary>Id khóa trong DB đã qua cổng X-API-Key; null = khóa cấu hình cũ (hoặc chưa qua cổng).</summary>
    public static Guid? ApiKeyId(this HttpContext http) => http.Items[ApiKeyFilter.KeyIdItem] as Guid?;
}
