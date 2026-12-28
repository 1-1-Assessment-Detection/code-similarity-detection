namespace CodeSimilarity.Api.Models;

// Bảng api_requests: sổ ghi từng lượt gọi API của Nhóm 1.2
public class ApiRequest
{
    public long Id { get; set; }
    public Guid? ApiKeyId { get; set; }               // null = khóa cấu hình cũ
    public string Method { get; set; } = "";
    public string Endpoint { get; set; } = "";        // vd "GET /api/v1/similarity/scans/{scanId}"
    public int StatusCode { get; set; }
    public Guid? ScanId { get; set; }                 // lượt quét do lượt gọi này tạo; null = không tạo lượt quét
    public DateTimeOffset CreatedAt { get; set; }
}
