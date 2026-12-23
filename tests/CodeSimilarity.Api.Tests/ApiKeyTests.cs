using CodeSimilarity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Tests;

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
