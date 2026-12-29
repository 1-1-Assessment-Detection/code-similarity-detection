using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;

namespace CodeSimilarity.Api.Services.Auth;

public enum CodePurpose { Register, ResetPassword }

// Mã xác thực email và đếm số lần đăng nhập sai. Lưu trong bộ nhớ: khởi động lại app thì mã cũ mất,
// người dùng chỉ cần bấm gửi lại.
public class AuthCodeStore(IMemoryCache cache)
{
    public const int CodeMinutes = 10;
    private const int MaxTriesPerCode = 5;
    private const int MaxCodesPerHour = 5;      // chặn dò mã bằng cách xin mã mới liên tục
    private const int MaxLoginFailures = 10;
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan LoginLockWindow = TimeSpan.FromMinutes(15);

    private readonly Lock _lock = new();

    // Trả về null nếu vừa gửi xong hoặc đã xin quá nhiều mã trong một giờ
    public string? Issue(CodePurpose purpose, string email)
    {
        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;
            if (cache.TryGetValue(CodeKey(purpose, email), out CodeEntry? last) && now - last!.SentAt < ResendCooldown)
                return null;

            var sentKey = $"sent:{email}";
            if (!cache.TryGetValue(sentKey, out Counter? sent))
                sent = cache.Set(sentKey, new Counter(), TimeSpan.FromHours(1));
            if (sent!.Value >= MaxCodesPerHour) return null;
            sent.Value++;

            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            cache.Set(CodeKey(purpose, email), new CodeEntry(code, now), TimeSpan.FromMinutes(CodeMinutes));
            return code;
        }
    }

    // Đúng mã thì dùng luôn (mỗi mã chỉ dùng được một lần)
    public bool Redeem(CodePurpose purpose, string email, string code)
    {
        lock (_lock)
        {
            if (!cache.TryGetValue(CodeKey(purpose, email), out CodeEntry? entry) || entry!.Tries >= MaxTriesPerCode)
                return false;
            if (entry.Code != code.Trim())
            {
                entry.Tries++;
                return false;
            }
            cache.Remove(CodeKey(purpose, email));
            return true;
        }
    }

    // Gửi mail thất bại thì bỏ mã, để người dùng thử lại được ngay
    public void Discard(CodePurpose purpose, string email) => cache.Remove(CodeKey(purpose, email));

    public bool IsLoginLocked(string email) =>
        cache.TryGetValue(FailKey(email), out Counter? c) && c!.Value >= MaxLoginFailures;

    public void RecordLoginFailure(string email)
    {
        lock (_lock)
        {
            if (!cache.TryGetValue(FailKey(email), out Counter? c))
                c = cache.Set(FailKey(email), new Counter(), LoginLockWindow);
            c!.Value++;
        }
    }

    public void ClearLoginFailures(string email) => cache.Remove(FailKey(email));

    private static string CodeKey(CodePurpose purpose, string email) => $"code:{purpose}:{email}";
    private static string FailKey(string email) => $"fail:{email}";

    private class CodeEntry(string code, DateTimeOffset sentAt)
    {
        public string Code { get; } = code;
        public DateTimeOffset SentAt { get; } = sentAt;
        public int Tries { get; set; }
    }

    private class Counter
    {
        public int Value { get; set; }
    }
}
