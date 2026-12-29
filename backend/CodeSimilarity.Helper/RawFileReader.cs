namespace CodeSimilarity.Helper;

/// <summary>
/// Đọc bất đồng bộ một file và trả ra nội dung thô (raw) dạng chuỗi, giữ nguyên không chỉnh sửa.
/// </summary>
public static class RawFileReader
{
    public static async Task<string> ReadAsync(string path, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Không tìm thấy file.", path);
        }

        return await File.ReadAllTextAsync(path, cancellationToken);
    }

    public static async Task<string> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
