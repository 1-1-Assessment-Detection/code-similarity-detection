using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CodeSimilarity.Api.Services.Auth;

// Gửi mã xác thực qua API HTTPS của Mailjet (Railway gói Hobby chặn SMTP). Cấu hình: mục "Mailjet".
public class EmailSender(HttpClient http, IConfiguration config, IWebHostEnvironment env, ILogger<EmailSender> logger)
{
    private const string SansFont = "-apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif";
    private const string MonoFont = "ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, 'Liberation Mono', monospace";
    private const string SiteUrl = "https://codesimilardetect.id.vn";
    private const string SiteDomain = "codesimilardetect.id.vn";
    private static readonly string PreheaderPadding = string.Concat(Enumerable.Repeat("&zwnj;&nbsp;", 40));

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

        var (subject, text, html) = BuildCodeEmail(purpose, code, to);

        var body = new
        {
            Messages = new[]
            {
                new
                {
                    From = new { Email = from, Name = "Code Similarity" },
                    To = new[] { new { Email = to } },
                    Subject = subject,
                    TextPart = text,
                    HTMLPart = html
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

    internal static (string Subject, string Text, string Html) BuildCodeEmail(CodePurpose purpose, string code, string? recipientEmail = null)
    {
        var minutes = AuthCodeStore.CodeMinutes;
        var (subject, title, description, preheader) = purpose == CodePurpose.Register
            ? ("Mã xác thực đăng ký — Code Similarity",
               "Xác thực địa chỉ email",
               "Cảm ơn bạn đã đăng ký tài khoản Code Similarity. Nhập mã bên dưới để hoàn tất xác thực:",
               $"Mã xác thực đăng ký Code Similarity của bạn là {code} (hết hạn sau {minutes} phút).")
            : ("Mã đặt lại mật khẩu — Code Similarity",
               "Đặt lại mật khẩu",
               "Chúng tôi nhận được yêu cầu đặt lại mật khẩu cho tài khoản Code Similarity của bạn. Nhập mã bên dưới để tiếp tục:",
               $"Mã đặt lại mật khẩu Code Similarity của bạn là {code} (hết hạn sau {minutes} phút).");

        var recipientTextLine = string.IsNullOrWhiteSpace(recipientEmail)
            ? string.Empty
            : $"\nÁp dụng cho: {recipientEmail}";
        var text = $"Code Similarity — {title}\n\n" +
                   $"Mã xác thực của bạn: {code}\n" +
                   $"Hết hạn sau {minutes} phút · Chỉ sử dụng một lần{recipientTextLine}\n\n" +
                   "Không chia sẻ mã này với bất kỳ ai. Nếu bạn không yêu cầu thao tác này, hãy bỏ qua email.";

        var html = BuildOtpHtml(subject, preheader, title, description, code, minutes, recipientEmail);
        return (subject, text, html);
    }

    private static string BuildOtpHtml(
        string subject,
        string preheader,
        string title,
        string description,
        string code,
        int expiryMinutes,
        string? recipientEmail)
    {
        var safeSubject = WebUtility.HtmlEncode(subject);
        var safePreheader = WebUtility.HtmlEncode(preheader);
        var safeTitle = WebUtility.HtmlEncode(title);
        var safeDescription = WebUtility.HtmlEncode(description);
        var safeCode = WebUtility.HtmlEncode(code);

        var safeEmail = string.IsNullOrWhiteSpace(recipientEmail) ? string.Empty : WebUtility.HtmlEncode(recipientEmail);
        var expirySentence = string.IsNullOrWhiteSpace(safeEmail)
            ? $"Mã chỉ sử dụng một lần và hết hạn sau <strong style=\"color: #0F172A;\">{expiryMinutes} phút</strong>."
            : $"Mã đã được gửi tới <a href=\"mailto:{safeEmail}\" style=\"color: #0F172A; font-weight: 600; text-decoration: none;\">{safeEmail}</a>, chỉ sử dụng một lần và hết hạn sau <strong style=\"color: #0F172A;\">{expiryMinutes} phút</strong>.";

        return $"""
            <!DOCTYPE html>
            <html lang="vi">
            <head>
              <meta charset="UTF-8">
              <meta name="viewport" content="width=device-width, initial-scale=1.0">
              <meta name="color-scheme" content="light">
              <meta name="supported-color-schemes" content="light">
              <meta name="format-detection" content="telephone=no, date=no, address=no, email=no">
              <title>{safeSubject}</title>
            </head>
            <body style="margin: 0; padding: 0; background-color: #F8FAFC;">
              <div style="display: none; font-size: 1px; line-height: 1px; color: #F8FAFC; max-height: 0; max-width: 0; opacity: 0; overflow: hidden; mso-hide: all;">{safePreheader}{PreheaderPadding}</div>
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" bgcolor="#F8FAFC" style="width: 100%; background-color: #F8FAFC;">
                <tr>
                  <td align="center" style="padding: 28px 12px 32px 12px;">
                    <!--[if mso]><table role="presentation" width="480" align="center" cellpadding="0" cellspacing="0" border="0"><tr><td><![endif]-->
                    <div style="width: 100%; max-width: 480px; margin: 0 auto;">
                      <table role="presentation" align="center" cellpadding="0" cellspacing="0" border="0" style="margin: 0 auto 20px auto; border-collapse: separate; border-spacing: 0;">
                        <tr>
                          <td width="30" height="30" align="center" valign="middle" bgcolor="#DC2626" style="width: 30px; height: 30px; background-color: #DC2626; border-radius: 6px; color: #FFFFFF; font-family: {MonoFont}; font-size: 11px; font-weight: 700; line-height: 30px; mso-line-height-rule: exactly; text-align: center;">&lt;/&gt;</td>
                          <td valign="middle" style="padding-left: 10px; font-family: {SansFont}; font-size: 20px; font-weight: 700; color: #0F172A; line-height: 1.2;">Code Similarity</td>
                        </tr>
                      </table>
                      <table role="presentation" width="100%" align="center" cellpadding="0" cellspacing="0" border="0" bgcolor="#FFFFFF" style="width: 100%; max-width: 480px; margin: 0 auto; background-color: #FFFFFF; border: 1px solid #E2E8F0; border-radius: 10px; border-collapse: separate; border-spacing: 0; overflow: hidden;">
                        <tr>
                          <td style="padding: 28px 28px 26px 28px;">
                            <h1 style="font-family: {SansFont}; font-size: 24px; font-weight: 700; color: #0F172A; line-height: 1.25; margin: 0 0 18px 0; text-align: left;">{safeTitle}</h1>
                            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" bgcolor="#F4F5F7" style="width: 100%; background-color: #F4F5F7; border: 1px solid #E2E8F0; border-radius: 6px; border-collapse: separate; border-spacing: 0; margin-bottom: 18px;">
                              <tr>
                                <td style="padding: 14px 16px; font-family: {SansFont}; font-size: 14px; line-height: 1.55; color: #1E293B; text-align: left;">{safeDescription}</td>
                              </tr>
                            </table>
                            <p style="font-family: {SansFont}; font-size: 14px; line-height: 1.6; color: #1E293B; margin: 0 0 18px 0; text-align: left;">{expirySentence}</p>
                            <p style="font-family: {SansFont}; font-size: 14px; font-weight: 600; color: #0F172A; margin: 0 0 8px 0; text-align: left;">Mã xác thực</p>
                            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" bgcolor="#F8FAFC" style="width: 100%; background-color: #F8FAFC; border: 1px solid #CBD5E1; border-radius: 8px; border-collapse: separate; border-spacing: 0; margin-bottom: 18px;">
                              <tr>
                                <td align="center" style="padding: 18px 16px; text-align: center;">
                                  <span style="font-family: {MonoFont}; font-size: 30px; font-weight: 700; color: #0F172A; line-height: 1.2; white-space: nowrap; letter-spacing: 8px; padding-left: 8px;">{safeCode}</span>
                                </td>
                              </tr>
                            </table>
                            <p style="font-family: {SansFont}; font-size: 13px; line-height: 1.55; color: #64748B; margin: 0; text-align: left;">Không chia sẻ mã này với bất kỳ ai. Nếu bạn không yêu cầu thao tác này, hãy bỏ qua email.</p>
                          </td>
                        </tr>
                      </table>
                      <table role="presentation" width="100%" align="center" cellpadding="0" cellspacing="0" border="0" style="width: 100%; max-width: 480px; margin: 0 auto;">
                        <tr>
                          <td align="center" style="padding-top: 18px;">
                            <p style="font-family: {SansFont}; font-size: 12px; color: #64748B; margin: 0 0 4px 0; text-align: center;">Code Similarity &middot; <a href="{SiteUrl}" style="color: #64748B; text-decoration: none;">{SiteDomain}</a></p>
                            <p style="font-family: {SansFont}; font-size: 12px; color: #94A3B8; margin: 0; text-align: center;">Email được gửi tự động từ hệ thống, vui lòng không trả lời.</p>
                          </td>
                        </tr>
                      </table>
                    </div>
                    <!--[if mso]></td></tr></table><![endif]-->
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }
}
