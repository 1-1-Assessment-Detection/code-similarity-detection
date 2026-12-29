using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Tests;

/// <summary>Sổ ghi lượt gọi API của Nhóm 1.2 (chỉ /similarity/scans*). Ghi sau khi trả phản hồi nên phải đợi.</summary>
public class ApiRequestLogTests(PostgresFixture pg) : ApiTestBase(pg)
{
    private const string Create = "POST /api/v1/similarity/scans";
    private const string Get = "GET /api/v1/similarity/scans/{scanId}";

    private async Task<int> CountAsync()
    {
        await using var ctx = Db.Context();
        return await ctx.ApiRequests.CountAsync();
    }

    private Task WaitForRowsAsync(int n) => Data.WaitUntilAsync(async () => await CountAsync() >= n, $"{n} dòng api_requests");

    [Fact]
    public async Task CreateAndGet_AreLoggedWithKey()
    {
        var (secret, key) = await Db.SeedKeyAsync();
        var client = Factory().Client(secret);

        var created = await (await client.PostAsJsonAsync($"{Data.Base}/scans", Data.ScanBody(submissions: [("a", Data.Sum), ("b", Data.SumRenamed)])))
            .JsonOf(HttpStatusCode.Accepted);
        await (await client.GetAsync($"{Data.Base}/scans/{created.Text("scan_id")}")).JsonOf();
        await WaitForRowsAsync(2);

        await using var ctx = Db.Context();
        var rows = await ctx.ApiRequests.OrderBy(r => r.Id).ToListAsync();
        Assert.Equal([(key.Id, "POST", Create, 202), (key.Id, "GET", Get, 200)],
            rows.Select(r => (r.ApiKeyId!.Value, r.Method, r.Endpoint, r.StatusCode)));
        var scan = await ctx.Scans.SingleAsync();
        Assert.Equal(key.Id, scan.ApiKeyId);
        Assert.Equal([scan.Id, null], rows.Select(r => r.ScanId));   // chỉ POST gắn với lượt quét
        await Data.WaitUntilAsync(async () =>
        {
            await using var c = Db.Context();
            return (await c.ApiKeys.SingleAsync()).LastUsedAt != null;
        }, "last_used_at");
    }

    [Fact]
    public async Task LegacyKey_IsLoggedWithNullKey()
    {
        await (await Factory().Client().GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.NotFound, "not_found");
        await WaitForRowsAsync(1);

        await using var ctx = Db.Context();
        var row = await ctx.ApiRequests.SingleAsync();
        Assert.Equal((null, Get, 404), (row.ApiKeyId, row.Endpoint, row.StatusCode));
        Assert.Null((await ctx.Scans.ToListAsync()).FirstOrDefault()?.ApiKeyId);
    }

    // Body vượt 20 MB bị chặn khi đọc body, trước bước gán tham số, vẫn phải có trong sổ
    [Fact]
    public async Task OversizedBody_IsLoggedAs413()
    {
        var (secret, key) = await Db.SeedKeyAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Data.Base}/scans")
        {
            Content = new StringContent(new string('x', 20 * 1024 * 1024 + 1), Encoding.UTF8, "application/json"),
        };
        request.Headers.ExpectContinue = true;
        var response = await KestrelFactory().Client(secret).SendAsync(request);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        await WaitForRowsAsync(1);

        await using var ctx = Db.Context();
        var row = await ctx.ApiRequests.SingleAsync();
        Assert.Equal((key.Id, Create, 413), (row.ApiKeyId!.Value, row.Endpoint, row.StatusCode));
    }

    [Fact]
    public async Task MalformedBody_IsLoggedAs400()
    {
        var (secret, _) = await Db.SeedKeyAsync();
        var response = await Factory().Client(secret).PostAsync($"{Data.Base}/scans", new StringContent("{", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await WaitForRowsAsync(1);

        await using var ctx = Db.Context();
        var row = await ctx.ApiRequests.SingleAsync();
        Assert.Equal((Create, 400), (row.Endpoint, row.StatusCode));
    }

    [Fact]
    public async Task AnalyzeEndpoints_AreNotLogged()
    {
        await (await Factory().Client().GetAsync($"{Data.Base}/analyze/scan_khongco")).AssertError(HttpStatusCode.NotFound, "not_found");
        await Task.Delay(300);
        Assert.Equal(0, await CountAsync());
    }

    [Fact]
    public async Task UnauthorizedRequest_IsNotLogged()
    {
        await (await Factory().Client("sai-khoa").GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.Unauthorized, "unauthorized");
        await Task.Delay(300);
        Assert.Equal(0, await CountAsync());
    }

    [Fact]
    public async Task RevokedKey_IsLoggedAs401_UnknownAndMissingKeysAreNot()
    {
        var (secret, key) = await Db.SeedKeyAsync(revokedAt: DateTimeOffset.UtcNow);
        var factory = Factory();
        foreach (var bad in new[] { null, "csd-" + new string('0', 32) })
            await (await factory.Client(bad).GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.Unauthorized, "unauthorized");
        await (await factory.Client(secret).GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.Unauthorized, "unauthorized");
        await (await factory.Client(secret).PostAsJsonAsync($"{Data.Base}/scans", Data.ScanBody(submissions: [("a", Data.Sum)])))
            .AssertError(HttpStatusCode.Unauthorized, "unauthorized");
        await WaitForRowsAsync(2);
        await Task.Delay(300);

        await using var ctx = Db.Context();
        var rows = await ctx.ApiRequests.OrderBy(r => r.Id).ToListAsync();
        Assert.Equal([(key.Id, Get, 401), (key.Id, Create, 401)], rows.Select(r => (r.ApiKeyId!.Value, r.Endpoint, r.StatusCode)));
        Assert.Empty(await ctx.Scans.ToListAsync());
        Assert.Null((await ctx.ApiKeys.SingleAsync()).LastUsedAt);   // lượt bị từ chối không tính là đã dùng khóa
        Assert.False(factory.Logs.Contains(secret));
    }

    [Fact]
    public async Task RevokedKey401_CountsAsFailedInUsage()
    {
        var owner = Db.SeedUser();
        var (secret, _) = await Db.SeedKeyAsync(owner: owner, revokedAt: DateTimeOffset.UtcNow);
        var factory = Factory();
        await (await factory.Client(secret).GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.Unauthorized, "unauthorized");
        await WaitForRowsAsync(1);

        var usage = await (await factory.PortalClient(owner).GetAsync("/api/v1/portal/usage")).JsonOf();

        var endpoint = Assert.Single(usage.GetProperty("endpoints").EnumerateArray());
        Assert.Equal((Get, 1, 0, 1), (endpoint.Text("endpoint"), endpoint.GetProperty("requests").GetInt32(),
            endpoint.GetProperty("succeeded").GetInt32(), endpoint.GetProperty("failed").GetInt32()));
    }

    [Fact]
    public async Task LogFailure_DoesNotBreakRequest()
    {
        var factory = Factory();
        await Db.SqlAsync("DROP TABLE api_requests");

        await (await factory.Client().GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.NotFound, "not_found");
        await Data.WaitUntilAsync(() => Task.FromResult(factory.Logs.Contains("Không ghi được lượt gọi API")), "log cảnh báo");
    }
}
