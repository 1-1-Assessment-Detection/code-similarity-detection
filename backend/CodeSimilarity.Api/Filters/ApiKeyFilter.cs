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
// Nhận ra khóa thì HttpContext.Items[KeyIdItem] = id khóa trong DB (null = khóa cấu hình), kể cả khóa đã thu hồi (vẫn 401)
// để ApiRequestLogFilter ghi sổ. Không nhận ra thì không có mục này.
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
            var key = await db.ApiKeys.Where(k => k.KeyHash == hash)
                .Select(k => new { k.Id, k.RevokedAt }).FirstOrDefaultAsync(context.HttpContext.RequestAborted);
            if (key != null) context.HttpContext.Items[KeyIdItem] = key.Id;
            if (key is { RevokedAt: null })
            {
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
    /// <summary>Id khóa trong DB mà cổng X-API-Key nhận ra; null = khóa cấu hình cũ (hoặc không nhận ra khóa).</summary>
    public static Guid? ApiKeyId(this HttpContext http) => http.Items[ApiKeyFilter.KeyIdItem] as Guid?;
}
