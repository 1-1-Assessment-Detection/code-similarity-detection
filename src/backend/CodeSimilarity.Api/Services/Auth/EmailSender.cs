using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CodeSimilarity.Api.Services.Auth;

// Gửi mã xác thực qua API HTTPS của Mailjet (Railway gói Hobby chặn SMTP). Cấu hình: mục "Mailjet".
public class EmailSender(HttpClient http, IConfiguration config, IWebHostEnvironment env, ILogger<EmailSender> logger)
{
    public async Task SendCodeAsync(string to, CodePurpose purpose, string code, CancellationToken ct)
    {
        var apiKey = config["Mailjet:ApiKey"];
        var secretKey = config["Mailjet:SecretKey"];
        var from = config["Mailjet:FromEmail"]; // phải là địa chỉ đã xác thực trên Mailjet
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(secretKey) || string.IsNullOrWhiteSpace(from))
        {
            // Máy dev chưa cấu hình email: in mã ra log để thử. Môi trường thật thì báo lỗi.
            if (!env.IsDevelopment()) throw new InvalidOperationException("Chưa cấu hình Mailjet:ApiKey / SecretKey / FromEmail.");
            logger.LogWarning("Chưa cấu hình email. Mã cho {Email}: {Code}", to, code);
            return;
        }

        var (subject, action) = purpose == CodePurpose.Register
            ? ("Mã xác thực đăng ký", "xác thực tài khoản")
            : ("Mã đặt lại mật khẩu", "đặt lại mật khẩu");
        var text = $"Mã để {action} của bạn là: {code}\n\nMã có hiệu lực {AuthCodeStore.CodeMinutes} phút. " +
                   "Nếu bạn không yêu cầu, hãy bỏ qua email này.";

        var body = new
        {
            Messages = new[]
            {
                new
                {
                    From = new { Email = from, Name = "Code Similarity" },
                    To = new[] { new { Email = to } },
                    Subject = subject,
                    TextPart = text
                }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.mailjet.com/v3.1/send")
        {
            // Giữ nguyên tên thuộc tính viết hoa theo đúng định dạng của Mailjet
            Content = JsonContent.Create(body, options: JsonSerializerOptions.Default)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{apiKey}:{secretKey}")));

        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"Mailjet trả lỗi {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync(ct)}");
    }
}
