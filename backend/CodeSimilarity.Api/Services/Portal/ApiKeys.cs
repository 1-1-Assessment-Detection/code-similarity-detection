using System.Security.Cryptography;
using System.Text;

namespace CodeSimilarity.Api.Services.Portal;

/// <summary>Sinh và băm khóa API của Nhóm 1.2. DB chỉ giữ bản băm SHA-256, khóa gốc chỉ trả một lần lúc tạo.</summary>
public static class ApiKeys
{
    public const string SecretPrefix = "csd-";
    public const string LegacyId = "legacy";               // khóa cấu hình CSD-API-KEY:Key trong số liệu Usage
    public const string LegacyName = "Khóa cũ (cấu hình)";

    public record NewKey(string Secret, string Hash, string Prefix, string Last4, string PublicId);

    public static NewKey Generate()
    {
        var secret = SecretPrefix + RandomNumberGenerator.GetHexString(32, lowercase: true);
        return new NewKey(secret, Hash(secret), secret[..8], secret[^4..], RandomNumberGenerator.GetHexString(32, lowercase: true));
    }

    // Khóa ngẫu nhiên dài nên SHA-256 là đủ (không cần bcrypt như mật khẩu), và tra được nhanh mỗi request
    public static string Hash(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    public static string Mask(string prefix, string last4) => $"{prefix}•••••{last4}";
}
