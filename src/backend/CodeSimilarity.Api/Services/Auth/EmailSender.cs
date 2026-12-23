using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace CodeSimilarity.Api.Services.Auth;

// Gửi mã xác thực qua SMTP (mặc định Gmail + App Password). Cấu hình: mục "Email".
public class EmailSender(IConfiguration config, IWebHostEnvironment env, ILogger<EmailSender> logger)
{
    public async Task SendCodeAsync(string to, CodePurpose purpose, string code, CancellationToken ct)
    {
        var user = config["Email:User"];
        var password = config["Email:AppPassword"];
        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
        {
            // Máy dev chưa cấu hình email: in mã ra log để thử. Môi trường thật thì báo lỗi.
            if (!env.IsDevelopment()) throw new InvalidOperationException("Chưa cấu hình Email:User / Email:AppPassword.");
            logger.LogWarning("Chưa cấu hình email. Mã cho {Email}: {Code}", to, code);
            return;
        }

        var (subject, action) = purpose == CodePurpose.Register
            ? ("Mã xác thực đăng ký", "xác thực tài khoản")
            : ("Mã đặt lại mật khẩu", "đặt lại mật khẩu");

        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress("Code Similarity", user));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("plain")
        {
            Text = $"Mã để {action} của bạn là: {code}\n\nMã có hiệu lực {AuthCodeStore.CodeMinutes} phút. " +
                   "Nếu bạn không yêu cầu, hãy bỏ qua email này."
        };

        using var client = new SmtpClient { Timeout = 15_000 };
        await client.ConnectAsync(config["Email:Host"] ?? "smtp.gmail.com", config.GetValue("Email:Port", 587),
            SecureSocketOptions.StartTls, ct);
        // Google hiển thị App Password có dấu cách, bỏ đi để dán thẳng vào cấu hình vẫn chạy
        await client.AuthenticateAsync(user, password.Replace(" ", ""), ct);
        await client.SendAsync(new SendRequest(message), ct);
        await client.DisconnectAsync(true, ct);
    }
}
