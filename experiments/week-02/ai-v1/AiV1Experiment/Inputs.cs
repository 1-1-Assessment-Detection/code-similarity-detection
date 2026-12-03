// Đọc đầu vào và dựng prompt: kiểm tra đường dẫn, đọc CSV và đánh số dòng mã nguồn.
using System.Text;
using System.Text.RegularExpressions;

namespace AiV1Experiment;
/// <summary>Tìm root repo và kiểm tra đường dẫn bài nộp trước khi đọc mã nguồn.</summary>
public static class RepoPaths
{
    /// <summary>Đi ngược từ thư mục bắt đầu đến thư mục chứa .git, hỗ trợ cả Git worktree.</summary>
    /// <param name="start">Thư mục bắt đầu; null dùng vị trí binary, không dùng working directory.</param>
    /// <exception cref="ArgumentException">Không tìm được thư mục tổ tiên có .git.</exception>
    public static string FindRoot(string? start = null)
    {
        for (var directory = new DirectoryInfo(start ?? AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            if (Directory.Exists(Path.Combine(directory.FullName, ".git")) || File.Exists(Path.Combine(directory.FullName, ".git")))
                return directory.FullName;
        throw new ArgumentException("Không tìm thấy root repo có .git từ vị trí chương trình.");
    }

    static bool Sensitive(string path) => path.Split(['/', '\\']).Any(part =>
        part.StartsWith(".env", StringComparison.OrdinalIgnoreCase) || part.Equals(".git", StringComparison.OrdinalIgnoreCase));

    /// <summary>Trả về đường dẫn tuyệt đối của bài nộp hợp lệ trong repo sau khi phân giải symlink.</summary>
    /// <param name="root">Root repo dùng làm ranh giới đọc bài nộp.</param>
    /// <param name="relativePath">Đường dẫn tương đối root, dùng dấu / và đuôi mã nguồn được phép.</param>
    /// <exception cref="ArgumentException">Đường dẫn nhạy cảm, vượt repo, thiếu file, sai loại hoặc vượt 200 KB.</exception>
    public static string ResolveSource(string root, string relativePath)
    {
        if (string.IsNullOrEmpty(relativePath) || relativePath.Contains('\\') || Path.IsPathRooted(relativePath))
            throw new ArgumentException("Đường dẫn bài phải tương đối root repo và dùng dấu /.");
        if (Sensitive(relativePath)) throw new ArgumentException("Không nhận đường dẫn chứa .env* hoặc .git.");
        root = Path.GetFullPath(root);
        string path = root;
        // Resolve từng thành phần để symlink thư mục cũng không vượt ra ngoài repo.
        foreach (string part in relativePath.Split('/'))
        {
            path = Path.GetFullPath(Path.Combine(path, part));
            FileSystemInfo entry = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
            if (entry.LinkTarget != null) path = entry.ResolveLinkTarget(true)?.FullName ?? path;
        }
        string resolvedRelative = Path.GetRelativePath(root, path);
        if (Path.IsPathRooted(resolvedRelative) || resolvedRelative == ".." || resolvedRelative.StartsWith(".." + Path.DirectorySeparatorChar) || !File.Exists(path))
            throw new ArgumentException("File bài nộp không tồn tại hoặc nằm ngoài repo.");
        if (Sensitive(resolvedRelative)) throw new ArgumentException("Không nhận đường dẫn chứa .env* hoặc .git.");
        if (!new[] { ".py", ".cpp", ".c", ".h", ".java" }.Contains(Path.GetExtension(path).ToLowerInvariant()))
            throw new ArgumentException("Chỉ nhận file .py/.cpp/.c/.h/.java.");
        if (new FileInfo(path).Length > 200 * 1024) throw new ArgumentException("File bài nộp vượt giới hạn 200 KB (204800 byte).");
        return path;
    }
}



/// <summary>Gom hai bài nộp và nhãn đối chiếu của một cặp; chỉ nội dung mã nguồn được dùng dựng prompt.</summary>
public sealed record Pair(string PairId, string PathA, string PathB, string SourceA, string SourceB,
    string ExpectedRisk = "", string Level = "", string Reason = "");

/// <summary>Đọc CSV cặp bài, kiểm tra định danh và nạp mã nguồn từ các đường dẫn đã xác thực.</summary>
public static class PairListReader
{
    /// <summary>Nạp danh sách cặp cùng mã nguồn UTF-8, giữ các cột nhãn tùy chọn để đối chiếu kết quả.</summary>
    /// <param name="csvPath">Đường dẫn CSV; đường dẫn bài trong CSV luôn tính từ root.</param>
    /// <param name="root">Root repo dùng để kiểm tra và đọc hai bài trong mỗi cặp.</param>
    /// <exception cref="ArgumentException">CSV thiếu cột/cặp, định danh sai/trùng hoặc đường dẫn bài không hợp lệ.</exception>
    public static List<Pair> Read(string csvPath, string root)
    {
        var rows = ParseCsv(File.ReadAllText(csvPath, new UTF8Encoding(false, true)));
        string[] header = rows.FirstOrDefault() ?? [];
        if (!new[] { "pair_id", "path_a", "path_b" }.All(header.Contains))
            throw new ArgumentException("CSV thiếu cột pair_id, path_a hoặc path_b.");
        var pairs = new List<Pair>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows.Skip(1))
        {
            string Get(string key)
            {
                int index = Array.IndexOf(header, key);
                return index >= 0 && index < row.Length ? row[index] : "";
            }
            string id = Get("pair_id");
            if (!Regex.IsMatch(id, @"\A[A-Za-z0-9][A-Za-z0-9_-]*\z") || !seen.Add(id))
                throw new ArgumentException("pair_id phải duy nhất, chỉ gồm chữ ASCII, số, _ hoặc -.");
            var a = RepoPaths.ResolveSource(root, Get("path_a"));
            var b = RepoPaths.ResolveSource(root, Get("path_b"));
            var utf8 = new UTF8Encoding(false, true);
            pairs.Add(new(id, Path.GetRelativePath(root, a).Replace('\\', '/'), Path.GetRelativePath(root, b).Replace('\\', '/'),
                File.ReadAllText(a, utf8), File.ReadAllText(b, utf8), Get("expected_risk"), Get("level"), Get("reason")));
        }
        if (pairs.Count == 0) throw new ArgumentException("CSV không có cặp nào.");
        return pairs;
    }

    /// <summary>Tách nội dung CSV thành hàng và ô, hỗ trợ BOM, ô có dấu phẩy, xuống dòng và nháy kép.</summary>
    /// <exception cref="ArgumentException">Ô có nháy kép chưa đóng.</exception>
    public static List<string[]> ParseCsv(string content)
    {
        content = content.TrimStart('\uFEFF');
        var rows = new List<string[]>();
        var cells = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false, hasContent = false;
        for (int i = 0; i < content.Length; i++)
        {
            char c = content[i];
            if (quoted)
            {
                if (c == '"')
                {
                    if (i + 1 < content.Length && content[i + 1] == '"') { cell.Append('"'); i++; }
                    else quoted = false;
                }
                else cell.Append(c);
                continue;
            }
            if (c == '"' && cell.Length == 0) { quoted = true; hasContent = true; }
            else if (c == ',') { cells.Add(cell.ToString()); cell.Clear(); hasContent = true; }
            else if (c is '\r' or '\n')
            {
                if (hasContent || cell.Length > 0 || cells.Count > 0)
                {
                    cells.Add(cell.ToString()); rows.Add(cells.ToArray());
                }
                cells.Clear(); cell.Clear(); hasContent = false;
                if (c == '\r' && i + 1 < content.Length && content[i + 1] == '\n') i++;
            }
            else { cell.Append(c); hasContent = true; }
        }
        if (quoted) throw new ArgumentException("CSV có dấu ngoặc kép chưa đóng.");
        if (hasContent || cells.Count > 0) { cells.Add(cell.ToString()); rows.Add(cells.ToArray()); }
        return rows;
    }
}


/// <summary>Chuẩn hóa cách đếm dòng và dựng prompt từ nội dung hai bài mà không đưa nhãn đối chiếu vào AI.</summary>
public static class PromptBuilder
{
    /// <summary>Chuẩn hóa CRLF và CR thành LF rồi tách dòng, bỏ phần tử rỗng cuối do newline kết thúc file.</summary>
    public static string[] SourceLines(string source)
    {
        var lines = source.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        // Chỉ bỏ phần tử do newline cuối tạo ra để prompt và validator dùng cùng tọa độ.
        return lines[^1] == "" ? lines[..^1] : lines;
    }

    /// <summary>Dựng user prompt có số dòng từ hai bài, kèm giới hạn tọa độ tương đồng theo bài A.</summary>
    public static string Build(string sourceA, string sourceB)
    {
        var a = SourceLines(sourceA);
        var b = SourceLines(sourceB);
        static string Numbered(string[] lines) => string.Join("\n", lines.Select((line, index) => $"{index + 1,4}: {line}"));
        // matched_lines luôn thuộc bài A; số đầu và cuối là một đoạn trong cùng bài.
        return $"BÀI A có {a.Length} dòng (to_line <= {a.Length}).\n=== BÀI A ===\n{Numbered(a)}\n\n=== BÀI B ===\n{Numbered(b)}";
    }
}
