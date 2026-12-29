using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace CodeSimilarity.Api.Services.Auth;

// Phiên đăng nhập bằng cookie HttpOnly
public static class Session
{
    private const string StampClaim = "stamp";
    private const string GoogleClaim = "google"; // phiên mở bằng nút Google

    public static Task SignInAsync(HttpContext http, User user, bool google = false) =>
        http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            Principal(user, google), new AuthenticationProperties { IsPersistent = true });

    public static ClaimsPrincipal Principal(User user, bool google)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Name ?? ""),
            new Claim(StampClaim, Stamp(user)),
        ], CookieAuthenticationDefaults.AuthenticationScheme);

        if (google) identity.AddClaim(new Claim(GoogleClaim, "true"));
        return new ClaimsPrincipal(identity);
    }

    public static bool SignedInWithGoogle(this ClaimsPrincipal principal) => principal.HasClaim(c => c.Type == GoogleClaim);

    // null = chưa đăng nhập
    public static Guid? UserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    // Đổi mật khẩu thì dấu này đổi theo, các phiên đăng nhập cũ bị thoát
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var id = context.Principal?.UserId();
        var user = id == null ? null : await db.Users.FindAsync([id.Value], context.HttpContext.RequestAborted);
        if (user != null && context.Principal!.FindFirstValue(StampClaim) == Stamp(user)) return;

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private static string Stamp(User user) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(user.PasswordHash ?? "")))[..16];
}
