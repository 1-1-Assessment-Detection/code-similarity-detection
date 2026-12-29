namespace CodeSimilarity.Api.Models;

// Bảng api_keys: khóa tạo trên trang nhà phát triển, mỗi khóa thuộc một tài khoản. Chỉ lưu bản băm, không lưu khóa gốc.
public class ApiKey
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public Guid? UserId { get; set; }                  // tài khoản sở hữu; null = khóa tạo trước 005
    public string PublicId { get; set; } = "";       // mã theo dõi hiện trên web
    public string KeyHash { get; set; } = "";        // SHA-256 hex của khóa
    public string Prefix { get; set; } = "";         // 8 ký tự đầu, vd csd-7f3a
    public string Last4 { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }    // khác null = đã thu hồi
}
