using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Dtos;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CodeSimilarity.Api.Filters;

// Cổng của trang nhà phát triển: phải đăng nhập bằng Google (chưa thì 401) và có role developer hoặc admin (không thì 403).
// Role đọc từ DB ở mỗi request, nên đổi trong DB là có hiệu lực ngay, không cần đăng nhập lại.
public class PortalAccessFilter(AppDbContext db) : IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (http.User.UserId() is not { } id || !http.User.SignedInWithGoogle())
        {
            context.Result = Error(StatusCodes.Status401Unauthorized, "unauthorized", "Hãy đăng nhập bằng Google.");
            return;
        }

        var user = await db.Users.FindAsync([id], http.RequestAborted);
        if (user?.Role is not (UserRoles.Developer or UserRoles.Admin))
        {
            context.Result = Error(StatusCodes.Status403Forbidden, "forbidden", "Tài khoản chưa được cấp quyền nhà phát triển.");
            return;
        }

        await next();
    }

    private static ObjectResult Error(int status, string error, string message) =>
        new(new ErrorResponse(error, message)) { StatusCode = status };
}
