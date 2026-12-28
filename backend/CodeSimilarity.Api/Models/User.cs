namespace CodeSimilarity.Api.Models;

// Bảng users
public class User
{
    public Guid Id { get; set; }
    public string? Name { get; set; }                // họ và tên
    public string Email { get; set; } = "";          // luôn lưu chữ thường
    public bool EmailVerified { get; set; }
    public string? PasswordHash { get; set; }        // bcrypt; null nếu chỉ đăng nhập Google
    public DateTimeOffset CreatedAt { get; set; }

    public List<UserIdentity> Identities { get; set; } = [];
}

// Bảng user_identities: một user liên kết được nhiều nhà cung cấp đăng nhập
public class UserIdentity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Provider { get; set; } = "";       // "google"
    public string ProviderUserId { get; set; } = ""; // claim "sub"

    public User User { get; set; } = null!;
}
