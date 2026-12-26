namespace CodeSimilarity.Api.Models;

// Bảng api_projects: nhãn nhóm khóa (ví dụ "Nhóm 1.2"), gieo sẵn trong 002_api_keys.sql
public class ApiProject
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

// Bảng api_keys: khóa Nhóm 1.2 tự tạo trên web. Chỉ lưu bản băm, không lưu khóa gốc.
public class ApiKey
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public Guid ProjectId { get; set; }
    public ApiProject Project { get; set; } = null!;
    public string PublicId { get; set; } = "";       // mã theo dõi hiện trên web
    public string KeyHash { get; set; } = "";        // SHA-256 hex của khóa
    public string Prefix { get; set; } = "";         // 8 ký tự đầu, vd csd-7f3a
    public string Last4 { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }    // khác null = đã thu hồi
}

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
