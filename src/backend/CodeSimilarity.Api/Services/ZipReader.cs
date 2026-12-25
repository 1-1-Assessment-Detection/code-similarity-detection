using System.IO.Compression;
using System.Text;

namespace CodeSimilarity.Api.Services;

public record ZipContent(List<InputFile> Submissions, string? TemplateName, string? TemplateCode, string Language);

/// <summary>Đọc file zip trong bộ nhớ: tìm file template, các bài nộp và xác định ngôn ngữ theo đuôi file.</summary>
public static class ZipReader
{
    public const int MaxFiles = 300;
    public const int MaxEntryBytes = 1024 * 1024;

    private static readonly Dictionary<string, string> Languages = new(StringComparer.OrdinalIgnoreCase)
    {
        [".cpp"] = "cpp", [".cc"] = "cpp", [".cxx"] = "cpp", [".h"] = "cpp", [".hpp"] = "cpp",
        [".py"] = "python",
    };

    /// <summary>Trả về nội dung zip, hoặc thông báo lỗi (để trả 400) nếu zip không hợp lệ.</summary>
    public static (ZipContent? Content, string? Error) Read(Stream zipStream)
    {
        try
        {
            // leaveOpen: stream còn được dùng lại để lưu file zip gốc lên R2
            using var zip = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true);
            var entries = zip.Entries
                .Where(e => e.Length > 0 && !IsHidden(e.FullName) && Languages.ContainsKey(Path.GetExtension(e.Name)))
                .ToList();

            if (entries.Count == 0) return (null, "Zip không có file code nào (hỗ trợ .cpp, .cc, .h, .py).");
            if (entries.Count > MaxFiles) return (null, $"Zip có quá {MaxFiles} file code.");
            if (entries.Any(e => e.Length > MaxEntryBytes)) return (null, "Có file lớn hơn 1 MB trong zip.");
            var duplicate = entries.GroupBy(e => e.FullName, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
            if (duplicate != null) return (null, $"Zip có nhiều file trùng đường dẫn: {duplicate.Key}.");

            var languages = entries.Select(e => Languages[Path.GetExtension(e.Name)]).Distinct().ToList();
            if (languages.Count > 1) return (null, "Zip chứa nhiều ngôn ngữ khác nhau, mỗi lần chỉ quét một ngôn ngữ.");

            // Template: file tên "template" (không phân biệt hoa thường), ưu tiên file nằm gần gốc zip nhất
            var templateEntry = entries
                .Where(e => Path.GetFileNameWithoutExtension(e.Name).Equals("template", StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => e.FullName.Count(c => c == '/'))
                .FirstOrDefault();

            var submissions = entries.Where(e => e != templateEntry)
                .Select(e => new InputFile(e.FullName, ReadText(e)))
                .OrderBy(f => f.Name, StringComparer.Ordinal)
                .ToList();
            if (submissions.Count == 0) return (null, "Zip không có bài nộp nào ngoài template.");

            return (new ZipContent(submissions, templateEntry?.FullName,
                templateEntry == null ? null : ReadText(templateEntry), languages[0]), null);
        }
        catch (InvalidDataException)
        {
            return (null, "File không phải zip hợp lệ.");
        }
    }

    private static bool IsHidden(string path) =>
        path.StartsWith("__MACOSX/", StringComparison.Ordinal)
        || path.Split('/').Any(p => p.StartsWith('.'));

    private static string ReadText(ZipArchiveEntry entry)
    {
        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
