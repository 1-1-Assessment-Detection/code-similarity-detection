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
    public string Role { get; set; } = UserRoles.User; // xem UserRoles

    public List<UserIdentity> Identities { get; set; } = [];
}

// Giá trị của cột users.role (khớp ràng buộc CHECK trong db/004_user_role.sql)
public static class UserRoles
{
    public const string User = "user";
    public const string Developer = "developer";
    public const string Admin = "admin";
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
