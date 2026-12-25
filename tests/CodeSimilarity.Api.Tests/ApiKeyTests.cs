using System.Net;
using System.Text.RegularExpressions;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services.Portal;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Tests;

internal static class Keys
{
    /// <summary>Gieo một khóa vào DB (dự án "Nhóm 1.2"), trả khóa gốc và bản ghi.</summary>
    public static async Task<(string Secret, ApiKey Key)> SeedKeyAsync(this TestDatabase db, string name = "nhom-1.2-test",
        string project = "Nhóm 1.2", DateTimeOffset? revokedAt = null)
    {
        var made = ApiKeys.Generate();
        await using var ctx = db.Context();
        var key = new ApiKey
        {
            Id = Guid.NewGuid(), Name = name, ProjectId = (await ctx.ApiProjects.SingleAsync(p => p.Name == project)).Id,
            PublicId = made.PublicId, KeyHash = made.Hash, Prefix = made.Prefix, Last4 = made.Last4,
            CreatedAt = DateTimeOffset.UtcNow, RevokedAt = revokedAt,
        };
        ctx.ApiKeys.Add(key);
        await ctx.SaveChangesAsync();
        return (made.Secret, key);
    }
}

/// <summary>Cổng X-API-Key nhận cả khóa cấu hình cũ lẫn khóa trong DB.</summary>
public class ApiKeyAuthTests(PostgresFixture pg) : ApiTestBase(pg)
{
    [Fact]
    public void Generate_HasExpectedShape()
    {
        var a = ApiKeys.Generate();
        var b = ApiKeys.Generate();
        Assert.Matches(new Regex("^csd-[0-9a-f]{32}$"), a.Secret);
        Assert.Equal(a.Secret[..8], a.Prefix);
        Assert.Equal(a.Secret[^4..], a.Last4);
        Assert.Equal(ApiKeys.Hash(a.Secret), a.Hash);
        Assert.Equal(64, a.Hash.Length);
        Assert.Matches(new Regex("^[0-9a-f]{32}$"), a.PublicId);
        Assert.NotEqual(a.Secret, b.Secret);
        Assert.Equal("csd-1234•••••abcd", ApiKeys.Mask("csd-1234", "abcd"));
    }

    [Fact]
    public async Task DbKey_IsAccepted()
    {
        var (secret, _) = await Db.SeedKeyAsync();
        var response = await Factory().Client(secret).GetAsync($"{Data.Base}/scans/scan_khongco");
        await response.AssertError(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task RevokedDbKey_IsRejected()
    {
        var (secret, _) = await Db.SeedKeyAsync(revokedAt: DateTimeOffset.UtcNow);
        var response = await Factory().Client(secret).GetAsync($"{Data.Base}/scans/scan_khongco");
        await response.AssertError(HttpStatusCode.Unauthorized, "unauthorized");
    }

    [Fact]
    public async Task LegacyKey_StillAccepted()
    {
        var client = Factory().Client();
        await (await client.GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.NotFound, "not_found");
        await (await client.GetAsync($"{Data.Base}/analyze/scan_khongco")).AssertError(HttpStatusCode.NotFound, "not_found");
    }

    // Khóa phát cho Nhóm 1.2 chỉ dùng cho /scans, không mở được API của web giảng viên (/analyze)
    [Fact]
    public async Task DbKey_IsRejectedOnAnalyzeEndpoints()
    {
        var (secret, _) = await Db.SeedKeyAsync();
        var response = await Factory().Client(secret).GetAsync($"{Data.Base}/analyze/scan_khongco");
        await response.AssertError(HttpStatusCode.Unauthorized, "unauthorized");
    }

    [Fact]
    public async Task UnknownKey_IsRejected()
    {
        var response = await Factory().Client("csd-" + new string('0', 32)).GetAsync($"{Data.Base}/scans/scan_khongco");
        await response.AssertError(HttpStatusCode.Unauthorized, "unauthorized");
    }
}

/// <summary>Bảng khóa API, dự án và sổ ghi lượt gọi (web Nhóm 1.2).</summary>
public class ApiKeySchemaTests(PostgresFixture pg) : ApiTestBase(pg)
{
    [Fact]
    public async Task SeededProjects_Exist()
    {
        await using var ctx = Db.Context();
        var names = await ctx.ApiProjects.Select(p => p.Name).OrderBy(n => n).ToListAsync();
        Assert.Equal(["Dự án mặc định", "Nhóm 1.2"], names);
    }

    [Fact]
    public async Task ApiKey_RoundTrips()
    {
        Guid keyId;
        Scan scan = Data.Scan();
        await using (var ctx = Db.Context())
        {
            var project = await ctx.ApiProjects.SingleAsync(p => p.Name == "Nhóm 1.2");
            var key = new ApiKey
            {
                Id = Guid.NewGuid(), Name = "nhom-1.2-test", ProjectId = project.Id,
                PublicId = new string('a', 32), KeyHash = new string('b', 64), Prefix = "csd-1234", Last4 = "abcd",
                CreatedAt = DateTimeOffset.UtcNow,
            };
            ctx.ApiKeys.Add(key);
            ctx.ApiRequests.Add(new ApiRequest
            {
                ApiKeyId = key.Id, Method = "GET", Endpoint = "GET /api/v1/similarity/scans/{scanId}", StatusCode = 200,
                CreatedAt = DateTimeOffset.UtcNow,
            });
            scan.ApiKeyId = key.Id;
            ctx.Scans.Add(scan);
            await ctx.SaveChangesAsync();
            keyId = key.Id;
        }

        await using var read = Db.Context();
        var stored = await read.ApiKeys.Include(k => k.Project).SingleAsync();
        Assert.Equal(("nhom-1.2-test", "Nhóm 1.2", new string('a', 32), new string('b', 64), "csd-1234", "abcd"),
            (stored.Name, stored.Project.Name, stored.PublicId, stored.KeyHash, stored.Prefix, stored.Last4));
        Assert.Null(stored.LastUsedAt);
        Assert.Null(stored.RevokedAt);
        var request = await read.ApiRequests.SingleAsync();
        Assert.True(request.Id > 0);
        Assert.Equal((keyId, "GET", 200), (request.ApiKeyId!.Value, request.Method, request.StatusCode));
        Assert.Equal(keyId, (await read.Scans.SingleAsync()).ApiKeyId);
    }
}
