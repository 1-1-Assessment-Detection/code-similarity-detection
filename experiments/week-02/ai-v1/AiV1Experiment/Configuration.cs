// Cấu hình: phân tích tham số CLI và nạp, kiểm tra cấu hình gọi AI.
using System.Collections;
using System.Globalization;

namespace AiV1Experiment;
/// <summary>Lưu các tùy chọn CLI để chọn cặp bài, xem prompt hoặc điều khiển lượt chạy.</summary>
public sealed record Options(string? Pairs = null, bool Run = false, string? Out = null,
    bool Force = false, string? Only = null, string? ShowPrompt = null, bool Help = false);

/// <summary>Chuyển tham số dòng lệnh thành tùy chọn thực nghiệm và từ chối cú pháp không hợp lệ.</summary>
public static class ArgumentParser
{
    /// <summary>Đọc danh sách tham số CLI và trả về tùy chọn, dùng mặc định cho cờ không được truyền.</summary>
    /// <exception cref="ArgumentException">Tham số lạ hoặc thiếu giá trị.</exception>
    public static Options Parse(string[] args)
    {
        var options = new Options();
        for (int i = 0; i < args.Length; i++)
        {
            string Value()
            {
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    throw new ArgumentException("Tham số CLI thiếu giá trị.");
                return args[++i];
            }
            options = args[i] switch
            {
                "--pairs" => options with { Pairs = Value() },
                "--run" => options with { Run = true },
                "--out" => options with { Out = Value() },
                "--force" => options with { Force = true },
                "--only" => options with { Only = Value() },
                "--show-prompt" => options with { ShowPrompt = Value() },
                "--help" or "-h" => options with { Help = true },
                _ => throw new ArgumentException("Tham số CLI không hợp lệ.")
            };
        }
        return options;
    }
}



/// <summary>Chứa endpoint, thông tin xác thực và giới hạn gọi AI cho một lượt thực nghiệm.</summary>
public sealed record EnvConfig(string Endpoint, string ApiKey, string Model,
    string Thinking = "disabled", int TimeoutSeconds = 120, int MaxTokens = 4096)
{
    /// <summary>Nạp cấu hình từ .env.local trong root repo và ghi đè bằng biến môi trường trước khi kiểm tra hợp lệ.</summary>
    /// <param name="root">Root repo chứa file cấu hình .env.local tùy chọn.</param>
    public static EnvConfig Load(string root)
    {
        string path = Path.Combine(root, ".env.local");
        string content;
        try { content = File.ReadAllText(path); }
        catch (FileNotFoundException) { content = ""; }
        var environment = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
            environment[(string)entry.Key] = (string)entry.Value!;
        return Parse(content, environment);
    }

    /// <summary>Chuyển nội dung cấu hình và biến môi trường thành cấu hình AI đã kiểm tra, không đọc file.</summary>
    /// <param name="content">Nội dung KEY=value, hỗ trợ comment cả dòng và giá trị bọc nháy.</param>
    /// <param name="environment">Biến môi trường ghi đè cả khi giá trị là chuỗi rỗng.</param>
    /// <exception cref="ArgumentException">Thiếu cấu hình bắt buộc hoặc giá trị không hợp lệ.</exception>
    public static EnvConfig Parse(string content, IReadOnlyDictionary<string, string> environment)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var raw in content.TrimStart('\uFEFF').Split('\n'))
        {
            string line = raw.Trim();
            int eq = line.IndexOf('=');
            if (line.Length == 0 || line.StartsWith('#') || eq < 0) continue;
            values[line[..eq].Trim()] = line[(eq + 1)..].Trim().Trim('"').Trim('\'');
        }
        // Biến môi trường rỗng vẫn ghi đè để cấu hình thiếu bị phát hiện, không dùng nhầm khóa trong file.
        foreach (var (key, value) in environment) values[key] = value;
        foreach (var key in new[] { "AI_ENDPOINT", "AI_MODEL", "AI_API_KEY" })
            if (!values.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value))
                throw new ArgumentException($"Thiếu {key}: đặt biến môi trường hoặc cấu hình .env.local ở root repo.");
        string thinking = values.GetValueOrDefault("AI_THINKING", "disabled");
        if (thinking is not ("disabled" or "enabled")) throw new ArgumentException("AI_THINKING phải là disabled hoặc enabled.");
        int Number(string key, int fallback)
        {
            if (!values.TryGetValue(key, out var text)) return fallback;
            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) || value <= 0)
                throw new ArgumentException($"{key} phải là số nguyên dương.");
            return value;
        }
        ValidateEndpoint(values["AI_ENDPOINT"].Trim());
        return new(values["AI_ENDPOINT"].Trim(), values["AI_API_KEY"].Trim(), values["AI_MODEL"].Trim(),
            thinking, Number("AI_TIMEOUT_SECONDS", 120), Number("AI_MAX_TOKENS", 4096));
    }

    /// <summary>Kiểm tra endpoint dùng HTTPS hoặc HTTP cục bộ trước khi gửi thông tin xác thực.</summary>
    /// <exception cref="ArgumentException">Endpoint không dùng HTTPS hoặc HTTP trên localhost/127.0.0.1.</exception>
    public static void ValidateEndpoint(string endpoint)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host) ||
            !(uri.Scheme == "https" || (uri.Scheme == "http" && uri.Host is "localhost" or "127.0.0.1")))
            throw new ArgumentException("AI_ENDPOINT phải dùng https; http chỉ dành cho localhost/127.0.0.1.");
    }
}
