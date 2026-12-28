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
