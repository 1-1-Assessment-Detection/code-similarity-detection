using Microsoft.Extensions.Configuration;

namespace CodeSimilarity.AIHarness;

/// <summary>
/// Cấu hình DeepSeek. Bind từ section "AIProvider" trong appsettings, ví dụ:
/// <c>config.GetSection("AIProvider").Get&lt;DeepSeekOptions&gt;()</c>
/// </summary>
public class DeepSeekOptions
{
    [ConfigurationKeyName("DEEPSEEK-API-KEY")]
    public string ApiKey { get; set; } = "";

    public string BaseUrl { get; set; } = "https://api.deepseek.com";

    public string Model { get; set; } = "deepseek-chat";

    /// <summary>Độ ngẫu nhiên của AI. Thấp (0) để kết quả ổn định khi chấm.</summary>
    public double Temperature { get; set; } = 0;
}
