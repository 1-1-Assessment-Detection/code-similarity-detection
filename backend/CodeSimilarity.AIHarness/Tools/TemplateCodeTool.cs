using System.Text.RegularExpressions;
using CodeSimilarity.AIHarness.Models;

namespace CodeSimilarity.AIHarness.Tools;

/// <summary>Implements <c>xem_code_mau_giang_vien</c>: trả code mẫu của giảng viên cho phiên quét.</summary>
public static class TemplateCodeTool
{
    public const string ToolName = "xem_code_mau_giang_vien";

    // Phiên quét thật mang sẵn template_code; thư mục dataset/ chỉ dùng khi chạy thực nghiệm.
    // Đề không có template là hợp lệ (trả null). Thiếu thư mục dataset là lỗi cấu hình.
    /// <summary>Đọc code mẫu của giảng viên từ phiên quét, hoặc từ thư mục dataset/ nếu không có.</summary>
    public static string? Read(ScanSessionContext session, string repositoryRoot)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!string.IsNullOrWhiteSpace(session.TemplateCode)) return session.TemplateCode;
        ArgumentException.ThrowIfNullOrWhiteSpace(repositoryRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(session.AssignmentId);
        var assignment = session.AssignmentId;
        // Chặn "../" và ký tự đại diện: chỉ nhận tên thư mục đề như problem_1
        if (!Regex.IsMatch(assignment, @"\A[A-Za-z0-9]+(?:[_-][A-Za-z0-9]+)*\z"))
            throw new ArgumentException("Use an exercise folder name (for example problem_1).", nameof(session));

        var (folder, extension) = session.Language switch
        {
            SourceLanguage.Python => ("python", ".py"),
            SourceLanguage.Cpp => ("cplusplus", ".cpp"),
            _ => throw new ArgumentOutOfRangeException(nameof(session), "Unsupported source language.")
        };
        var catalog = Path.Combine(repositoryRoot, "dataset", folder);
        if (!Directory.Exists(catalog))
            throw new DirectoryNotFoundException($"Template catalog not found: {catalog}");

        var file = Path.Combine(catalog, assignment, "template" + extension);
        if (!File.Exists(file)) return null;

        var code = File.ReadAllText(file);
        if (string.IsNullOrWhiteSpace(code))
            throw new InvalidDataException($"Empty template for exercise {assignment} and {session.Language}.");
        return code;
    }
}
