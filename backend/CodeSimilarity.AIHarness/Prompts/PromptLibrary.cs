namespace CodeSimilarity.AIHarness;

/// <summary>
/// Đọc prompt từ các file .txt trong thư mục Prompts (được nhúng vào dll lúc build).
/// Sửa prompt: sửa file .txt rồi chạy lại, không cần sửa code C#.
/// </summary>
public static class PromptLibrary
{
    private static readonly System.Reflection.Assembly Assembly = typeof(PromptLibrary).Assembly;

    /// <param name="path">Đường dẫn trong thư mục Prompts, ví dụ "PairCheck/v2/system.txt".</param>
    public static string Load(string path)
    {
        var name = "Prompts/" + path.Replace('\\', '/');
        // Tên tài nguyên nhúng có thể mang dấu "\" khi build trên Windows
        var resource = Assembly.GetManifestResourceNames().FirstOrDefault(n => n.Replace('\\', '/') == name)
                       ?? throw new FileNotFoundException($"Không có file prompt {name}.");
        using var stream = Assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Replace("\r\n", "\n").TrimEnd('\n');
    }
}

/// <summary>Bộ prompt AI Lớp 2 của một phiên bản, nằm ở Prompts/PairCheck/{version}/.</summary>
/// <param name="System">system.txt: vai trò, định nghĩa mức nghi vấn, định dạng JSON.</param>
/// <param name="User">user.txt: chỗ chèn {NONCE}, {LANGUAGE}, {SIMILARITY} (v5 không còn), {LINES_A}, {LINES_B}, {CODE_A}, {CODE_B}.</param>
public sealed record PairCheckPrompt(string Version, string System, string User)
{
    public const string CurrentVersion = "v5";

    /// <summary>Prompt có yêu cầu AI trả thêm dòng của bài B (trường "matched_lines_b", có từ v3) hay không.</summary>
    public bool HasLinesB => System.Contains("\"matched_lines_b\"");

    /// <summary>Prompt có yêu cầu AI tự chấm phần trăm (trường "similarity_percent", có từ v5) hay không.</summary>
    public bool HasPercent => System.Contains("\"similarity_percent\"");

    public static PairCheckPrompt Load(string version) => new(version,
        PromptLibrary.Load($"PairCheck/{version}/system.txt"),
        PromptLibrary.Load($"PairCheck/{version}/user.txt"));
}
