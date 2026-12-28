using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace CodeSimilarity.AIHarness;

/// <summary>
/// Cấu hình AI (dịch vụ chuẩn OpenAI Chat Completions, ví dụ 9router). Lấy từ section "AIProvider":
/// ApiKey, BaseUrl (vd. https://9router-dev.up.railway.app/v1), Model, Temperature, ReasoningEffort, Workers.
/// Code không ghi sẵn địa chỉ; không ghi Model thì dùng combo của nhóm trên 9router.
/// </summary>
public class AiProviderOptions
{
    /// <summary>Combo model của nhóm trên 9router, dùng khi cấu hình không ghi AIProvider:Model.</summary>
    public const string DefaultModel = "cds-combo";

    public string ApiKey { get; set; } = "";

    public string BaseUrl { get; set; } = "";

    public string Model { get; set; } = DefaultModel;

    /// <summary>Độ ngẫu nhiên của AI. Thấp (0) để kết quả ổn định khi chấm.</summary>
    public double Temperature { get; set; } = 0;

    /// <summary>Mức suy luận của AI: "low", "medium" hoặc "high". null thì không gửi, model dùng mức mặc định của nó.</summary>
    public string? ReasoningEffort { get; set; }

    /// <summary>
    /// Số cặp AI chấm cùng lúc trong một lượt quét, cũng là số lượt gọi AI cùng lúc nhiều nhất của cả hệ thống (xem <see cref="Gate"/>).
    /// </summary>
    public int Workers { get; set; } = AiPairWorkers.DefaultWorkers;

    private AiCallGate? _gate;

    /// <summary>Cổng chung cho mọi lượt gọi AI dùng cấu hình này; tạo ở lần dùng đầu, sau đó đổi Workers không còn tác dụng.</summary>
    public AiCallGate Gate => LazyInitializer.EnsureInitialized(ref _gate, () => new AiCallGate(Workers));

    /// <summary>Dịch vụ AI báo bận (429, 503) hoặc đứt kết nối thì chờ lần lượt các khoảng này rồi gửi lại; hết danh sách thì báo lỗi.</summary>
    public IReadOnlyList<TimeSpan> BusyRetryDelays { get; set; } =
        [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10)];

    /// <summary>
    /// Đọc section "AIProvider". Trả về null nếu chưa có khóa (không dùng AI).
    /// Có khóa mà thiếu BaseUrl thì báo lỗi ngay, để cấu hình sai lộ ra lúc khởi động.
    /// </summary>
    public static AiProviderOptions? FromConfiguration(IConfiguration section)
    {
        // Tên cũ "DEEPSEEK-API-KEY" vẫn đọc được trong lúc chuyển sang "ApiKey"
        var key = Value(section, "ApiKey") ?? Value(section, "DEEPSEEK-API-KEY");
        if (key == null) return null;

        var baseUrl = Value(section, "BaseUrl")
                      ?? throw new InvalidOperationException("Đã có khóa AI nhưng thiếu AIProvider:BaseUrl trong cấu hình.");
        var options = new AiProviderOptions { ApiKey = key, BaseUrl = baseUrl, Model = Value(section, "Model") ?? DefaultModel };

        if (Value(section, "Temperature") is { } t) options.Temperature = double.Parse(t, CultureInfo.InvariantCulture);
        if (Value(section, "ReasoningEffort") is { } effort)
            options.ReasoningEffort = effort.ToLowerInvariant() is "low" or "medium" or "high"
                ? effort.ToLowerInvariant()
                : throw new InvalidOperationException($"AIProvider:ReasoningEffort phải là low, medium hoặc high (hoặc để trống), đang là '{effort}'.");
        if (Value(section, "Workers") is { } w)
            options.Workers = int.TryParse(w, NumberStyles.None, CultureInfo.InvariantCulture, out var workers) && workers > 0
                ? workers
                : throw new InvalidOperationException($"AIProvider:Workers phải là số nguyên từ 1 trở lên, đang là '{w}'.");
        return options;
    }

    private static string? Value(IConfiguration section, string name) =>
        string.IsNullOrWhiteSpace(section[name]) ? null : section[name]!.Trim();
}
