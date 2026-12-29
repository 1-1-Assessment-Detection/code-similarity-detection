using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Dtos;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services.Auth;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Controllers;

/// <summary>Đăng ký, đăng nhập (email hoặc Google), đặt lại mật khẩu. Dùng cho Web UI, không cần X-API-Key.</summary>
[ApiController]
[Route("api/v1/auth")]
public class AuthController(AppDbContext db, AuthCodeStore codes, EmailSender mail, IConfiguration config,
    ILogger<AuthController> logger) : ControllerBase
{
    public const string MailRateLimit = "auth-mail";
    private const string Google = "google";
    private const int WorkFactor = 12;
    private const int MinPasswordLength = 12;    // khớp form trên web
    private const int MaxNameLength = 100;
    private const string CodeSentMessage = "Đã gửi mã xác thực tới email. Nếu chưa thấy, kiểm tra thư rác hoặc đợi 1 phút rồi gửi lại.";

    // Frontend cần Client ID để hiện nút Google (null = chưa bật)
    [HttpGet("config")]
    public IActionResult Config() => Ok(new AuthConfigResponse(GoogleClientId));

    [HttpGet("me")]
    public IActionResult Me()
    {
        if (User.UserId() is not { } id) return Ok(new SessionResponse(null));
        var name = User.FindFirstValue(ClaimTypes.Name);
        return Ok(new SessionResponse(new UserDto(id, string.IsNullOrEmpty(name) ? null : name, User.FindFirstValue(ClaimTypes.Email)!)));
    }

    // Lưu tài khoản ở trạng thái chưa xác thực rồi gửi mã. Đăng ký lại khi chưa xác thực = đổi mật khẩu + gửi mã mới.
    [HttpPost("register")]
    [EnableRateLimiting(MailRateLimit)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (name.Length is 0 or > MaxNameLength) return Error(400, "bad_request", "Họ và tên không được trống và tối đa 100 ký tự.");
        var email = NormalizeEmail(request.Email);
        if (email == null) return Error(400, "bad_request", "Email không hợp lệ.");
        if (CheckPassword(request.Password) is { } passwordError) return Error(400, "bad_request", passwordError);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is { EmailVerified: true })
            return Error(409, "email_taken", "Email đã có tài khoản. Hãy đăng nhập, hoặc dùng \"Quên mật khẩu\".");

        if (user == null)
        {
            user = new User { Id = Guid.NewGuid(), Email = email, CreatedAt = DateTimeOffset.UtcNow };
            db.Users.Add(user);
        }
        user.Name = name;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, WorkFactor);
        await db.SaveChangesAsync(ct);

        return await SendCode(CodePurpose.Register, email, ct);
    }

    // Cần cả mật khẩu: nếu người khác đăng ký đè email này, mã đúng cũng không kích hoạt được mật khẩu của họ
    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        if (email == null || !codes.Redeem(CodePurpose.Register, email, request.Code))
            return Error(400, "invalid_code", "Mã không đúng hoặc đã hết hạn.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user?.PasswordHash == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Error(400, "password_mismatch", "Mật khẩu không khớp. Hãy đăng ký lại để nhận mã mới.");

        user.EmailVerified = true;
        await db.SaveChangesAsync(ct);
        return await SignIn(user);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(EmailPasswordRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        if (email == null) return Error(400, "bad_request", "Email không hợp lệ.");
        if (codes.IsLoginLocked(email))
            return Error(429, "too_many_attempts", "Đăng nhập sai quá nhiều lần. Thử lại sau 15 phút.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user?.PasswordHash == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            codes.RecordLoginFailure(email);
            return Error(401, "invalid_credentials", "Email hoặc mật khẩu không đúng. Nếu bạn từng đăng nhập bằng Google, hãy dùng nút Google.");
        }

        if (!user.EmailVerified)
        {
            var sent = await SendCode(CodePurpose.Register, email, ct);
            return sent is OkObjectResult
                ? Error(403, "email_not_verified", "Email chưa được xác thực. " + CodeSentMessage)
                : sent;
        }

        codes.ClearLoginFailures(email);
        return await SignIn(user);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new SessionResponse(null));
    }

    // Luôn trả cùng một câu, không tiết lộ email nào có tài khoản
    [HttpPost("forgot-password")]
    [EnableRateLimiting(MailRateLimit)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        if (email == null) return Error(400, "bad_request", "Email không hợp lệ.");

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            await SendCode(CodePurpose.ResetPassword, email, ct);

        return Ok(new MessageResponse("Nếu email đã đăng ký, mã đặt lại mật khẩu đã được gửi."));
    }

    // Cũng là cách để tài khoản tạo bằng Google đặt thêm mật khẩu
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        if (CheckPassword(request.NewPassword) is { } passwordError) return Error(400, "bad_request", passwordError);
        if (email == null || !codes.Redeem(CodePurpose.ResetPassword, email, request.Code))
            return Error(400, "invalid_code", "Mã không đúng hoặc đã hết hạn.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user == null) return Error(400, "invalid_code", "Mã không đúng hoặc đã hết hạn.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, WorkFactor);
        user.EmailVerified = true; // nhận được mã nghĩa là đúng chủ email
        await db.SaveChangesAsync(ct);
        codes.ClearLoginFailures(email);
        return Ok(new MessageResponse("Đã đổi mật khẩu. Hãy đăng nhập bằng mật khẩu mới."));
    }

    // Frontend lấy ID token từ Google rồi gửi lên. Tài khoản được tìm theo "sub", không theo email.
    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin(GoogleLoginRequest request, CancellationToken ct)
    {
        if (GoogleClientId is not { } clientId)
            return Error(503, "google_disabled", "Đăng nhập Google chưa được cấu hình.");

        GoogleJsonWebSignature.Payload payload;
        try
        {
            // Kiểm chữ ký, nơi phát hành, hạn dùng và đúng ứng dụng của mình
            payload = await GoogleJsonWebSignature.ValidateAsync(request.IdToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = [clientId] });
        }
        catch (InvalidJwtException ex)
        {
            logger.LogWarning("ID token Google không hợp lệ: {Message}", ex.Message);
            return Error(401, "invalid_token", "Không xác thực được tài khoản Google.");
        }

        var identity = await db.UserIdentities.Include(i => i.User)
            .FirstOrDefaultAsync(i => i.Provider == Google && i.ProviderUserId == payload.Subject, ct);
        if (identity != null) return await SignIn(identity.User, google: true);

        // Lần đầu dùng Google này: cần email đã xác thực để tạo hoặc liên kết tài khoản
        var email = NormalizeEmail(payload.Email);
        if (email == null || !payload.EmailVerified)
            return Error(403, "email_not_verified", "Email của tài khoản Google chưa được xác thực.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user == null)
        {
            var name = payload.Name?.Trim();
            if (name?.Length > MaxNameLength) name = name[..MaxNameLength];
            user = new User { Id = Guid.NewGuid(), Name = name, Email = email, EmailVerified = true, CreatedAt = DateTimeOffset.UtcNow };
            db.Users.Add(user);
        }
        else
        {
            // Chỉ tự liên kết khi Google là bên quản lý email đó (Gmail hoặc Google Workspace)
            if (!email.EndsWith("@gmail.com") && string.IsNullOrEmpty(payload.HostedDomain))
                return Error(409, "email_taken", "Email đã có tài khoản. Hãy đăng nhập bằng mật khẩu.");

            if (!user.EmailVerified)
            {
                // Mật khẩu này chưa từng được chủ email xác nhận, có thể do người khác đặt trước
                user.PasswordHash = null;
                user.EmailVerified = true;
            }
        }

        db.UserIdentities.Add(new UserIdentity { Id = Guid.NewGuid(), User = user, Provider = Google, ProviderUserId = payload.Subject });
        await db.SaveChangesAsync(ct);
        return await SignIn(user, google: true);
    }

    private string? GoogleClientId =>
        string.IsNullOrWhiteSpace(config["Google:ClientId"]) ? null : config["Google:ClientId"];

    private async Task<IActionResult> SendCode(CodePurpose purpose, string email, CancellationToken ct)
    {
        var code = codes.Issue(purpose, email);
        if (code != null)
        {
            try
            {
                await mail.SendCodeAsync(email, purpose, code, ct);
            }
            catch (Exception ex)
            {
                codes.Discard(purpose, email);
                logger.LogError(ex, "Gửi email thất bại");
                // 503 thay vì 502: Cloudflare thay nội dung của 502 bằng trang lỗi riêng, người dùng mất câu thông báo
                return Error(503, "email_failed", "Không gửi được email. Vui lòng thử lại sau.");
            }
        }
        return Ok(new MessageResponse(CodeSentMessage));
    }

    private async Task<IActionResult> SignIn(User user, bool google = false)
    {
        await Session.SignInAsync(HttpContext, user, google);
        return Ok(new SessionResponse(new UserDto(user.Id, user.Name, user.Email)));
    }

    private ObjectResult Error(int status, string error, string message) =>
        StatusCode(status, new ErrorResponse(error, message));

    private static string? NormalizeEmail(string? input)
    {
        var email = input?.Trim().ToLowerInvariant();
        return email is { Length: <= 254 } && MailAddress.TryCreate(email, out var parsed) && parsed.Address == email
            ? email : null;
    }

    // bcrypt chỉ đọc 72 byte đầu nên chặn mật khẩu dài hơn
    private static string? CheckPassword(string password) =>
        password.Length < MinPasswordLength ? $"Mật khẩu phải có ít nhất {MinPasswordLength} ký tự."
        : Encoding.UTF8.GetByteCount(password) > 72 ? "Mật khẩu quá dài (tối đa 72 ký tự không dấu)."
        : null;
}
