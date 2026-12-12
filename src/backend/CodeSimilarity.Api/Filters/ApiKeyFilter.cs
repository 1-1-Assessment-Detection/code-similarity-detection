using CodeSimilarity.Api.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CodeSimilarity.Api.Filters;

// Xác thực header X-API-Key so với cấu hình CSD-API-KEY:Key. Sai/thiếu -> 401.
public class ApiKeyFilter(IConfiguration config) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var expected = config["CSD-API-KEY:Key"];
        var provided = context.HttpContext.Request.Headers["X-API-Key"].ToString();

        var ok = !string.IsNullOrEmpty(expected)
            && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(expected),
                System.Text.Encoding.UTF8.GetBytes(provided));

        if (!ok)
        {
            context.Result = new ObjectResult(new ErrorResponse("unauthorized", "Thiếu hoặc sai API key."))
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };
            return;
        }
        await next();
    }
}
