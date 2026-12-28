using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Models;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Filters;

// Ghi sổ mỗi lượt gọi API của Nhóm 1.2 (dùng cho màn Usage ở khu vực API), sau khi đã trả phản hồi để có mã trả về thật.
// Là resource filter (trước bước đọc body) nên cả lượt bị chặn lúc đọc body (413, body sai) cũng được ghi.
// Đặt sau ApiKeyFilter: khóa sai (401) không vào tới đây nên không ghi. Ghi lỗi thì request vẫn bình thường, chỉ log cảnh báo.
public class ApiRequestLogFilter(IServiceScopeFactory scopes, TimeProvider time, ILogger<ApiRequestLogFilter> logger) : IAsyncResourceFilter
{
    /// <summary>Action đặt id lượt quét vừa tạo vào HttpContext.Items với tên này.</summary>
    public const string ScanIdItem = "CreatedScanId";

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var http = context.HttpContext;
        var method = http.Request.Method;
        var endpoint = $"{method} /{context.ActionDescriptor.AttributeRouteInfo?.Template}";

        http.Response.OnCompleted(async () =>
        {
            try
            {
                var keyId = http.ApiKeyId();
                var now = time.GetUtcNow();
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.ApiRequests.Add(new ApiRequest
                {
                    ApiKeyId = keyId, Method = method, Endpoint = endpoint, StatusCode = http.Response.StatusCode, CreatedAt = now,
                    ScanId = http.Items[ScanIdItem] as Guid?,
                });
                await db.SaveChangesAsync();
                if (keyId != null)
                    await db.ApiKeys.Where(k => k.Id == keyId).ExecuteUpdateAsync(s => s.SetProperty(k => k.LastUsedAt, now));
            }
            catch (Exception ex)
            {
                logger.LogWarning("Không ghi được lượt gọi API: {Message}", ex.Message);
            }
        });

        await next();
    }
}
