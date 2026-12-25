using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace CodeSimilarity.AIHarness;

/// <summary>
/// Cấu hình AI (dịch vụ chuẩn OpenAI Chat Completions, ví dụ 9router). Lấy từ section "AIProvider":
/// ApiKey, BaseUrl (vd. https://9router-dev.up.railway.app/v1), Model, Temperature.
/// Code không ghi sẵn địa chỉ; không ghi Model thì dùng combo của nhóm trên 9router.
/// </summary>
public class DeepSeekOptions
{
    /// <summary>Combo model của nhóm trên 9router, dùng khi cấu hình không ghi AIProvider:Model.</summary>
    public const string DefaultModel = "cds-combo";

    public string ApiKey { get; set; } = "";

    public string BaseUrl { get; set; } = "";

    public string Model { get; set; } = DefaultModel;

    /// <summary>Độ ngẫu nhiên của AI. Thấp (0) để kết quả ổn định khi chấm.</summary>
    public double Temperature { get; set; } = 0;

    /// <summary>
    /// Đọc section "AIProvider". Trả về null nếu chưa có khóa (không dùng AI).
    /// Có khóa mà thiếu BaseUrl thì báo lỗi ngay, để cấu hình sai lộ ra lúc khởi động.
    /// </summary>
    public static DeepSeekOptions? FromConfiguration(IConfiguration section)
    {
        // Tên cũ "DEEPSEEK-API-KEY" vẫn đọc được trong lúc chuyển sang "ApiKey"
        var key = Value(section, "ApiKey") ?? Value(section, "DEEPSEEK-API-KEY");
        if (key == null) return null;

        var baseUrl = Value(section, "BaseUrl")
                      ?? throw new InvalidOperationException("Đã có khóa AI nhưng thiếu AIProvider:BaseUrl trong cấu hình.");
        var options = new DeepSeekOptions { ApiKey = key, BaseUrl = baseUrl, Model = Value(section, "Model") ?? DefaultModel };

        if (Value(section, "Temperature") is { } t) options.Temperature = double.Parse(t, CultureInfo.InvariantCulture);
        return options;
    }

    private static string? Value(IConfiguration section, string name) =>
        string.IsNullOrWhiteSpace(section[name]) ? null : section[name]!.Trim();
}
