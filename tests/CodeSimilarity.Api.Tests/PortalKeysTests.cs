using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CodeSimilarity.Api.Services.Portal;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Tests;

/// <summary>API quản lý khóa của trang nhà phát triển (/api/v1/portal).</summary>
public class PortalKeysTests(PostgresFixture pg) : ApiTestBase(pg)
{
    private const string Portal = "/api/v1/portal";

    private async Task<Guid> ProjectIdAsync(string name)
    {
        await using var ctx = Db.Context();
        return (await ctx.ApiProjects.SingleAsync(p => p.Name == name)).Id;
    }

    private static async Task<JsonElement> CreateAsync(HttpClient client, string name, Guid projectId) =>
        await (await client.PostAsJsonAsync($"{Portal}/keys", new { name, project_id = projectId })).JsonOf(HttpStatusCode.Created);

    [Fact]
    public async Task Projects_AreListed()
    {
        var json = await (await Factory().PortalClient(Db).GetAsync($"{Portal}/projects")).JsonOf();
        Assert.Equal(["Dự án mặc định", "Nhóm 1.2"], json.EnumerateArray().Select(p => p.Text("name")));
        Assert.All(json.EnumerateArray(), p => Assert.Equal(["id", "name"], p.Keys()));
    }

    [Fact]
    public async Task Create_ReturnsSecretOnce_AndStoresOnlyHash()
    {
        var client = Factory().PortalClient(Db);
        var json = await CreateAsync(client, "  nhom-1.2-staging  ", await ProjectIdAsync("Nhóm 1.2"));

        var secret = json.Text("secret");
        var key = json.GetProperty("key");
        Assert.Matches(new Regex("^csd-[0-9a-f]{32}$"), secret);
        Assert.Equal("nhom-1.2-staging", key.Text("name"));
        Assert.Equal(secret[..8] + "•••••" + secret[^4..], key.Text("masked_key"));
        Assert.Equal("Nhóm 1.2", key.GetProperty("project").Text("name"));
        Assert.Equal(["created_at", "id", "last_used_at", "masked_key", "name", "project", "public_id", "revoked_at"], key.Keys());
        Assert.Equal(JsonValueKind.Null, key.GetProperty("last_used_at").ValueKind);

        await using var ctx = Db.Context();
        var stored = await ctx.ApiKeys.SingleAsync();
        Assert.Equal(ApiKeys.Hash(secret), stored.KeyHash);
        Assert.DoesNotContain(secret, new[] { stored.Name, stored.PublicId, stored.KeyHash, stored.Prefix, stored.Last4 });

        var list = await (await client.GetAsync($"{Portal}/keys")).JsonOf();
        Assert.DoesNotContain(secret, list.GetRawText());
    }

    [Fact]
    public async Task Create_KeyWorksForScans()
    {
        var factory = Factory();
        var secret = (await CreateAsync(factory.PortalClient(Db), "k", await ProjectIdAsync("Nhóm 1.2"))).Text("secret");
        await (await factory.Client(secret).GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task Create_RejectsBadInput()
    {
        var client = Factory().PortalClient(Db);
        var project = await ProjectIdAsync("Nhóm 1.2");
        foreach (var (name, projectId) in new[] { ("", project), ("   ", project), (new string('x', 101), project), ("ok", Guid.NewGuid()) })
            await (await client.PostAsJsonAsync($"{Portal}/keys", new { name, project_id = projectId })).AssertError(HttpStatusCode.BadRequest, "bad_request");
        await using var ctx = Db.Context();
        Assert.Equal(0, await ctx.ApiKeys.CountAsync());
    }

    // Tối đa 10 khóa còn hiệu lực mỗi dự án; khóa đã thu hồi và khóa của dự án khác không tính
    [Fact]
    public async Task Create_StopsAtLimit_UntilAKeyIsRevoked()
    {
        var client = Factory().PortalClient(Db);
        var nhom = await ProjectIdAsync("Nhóm 1.2");
        var first = (await CreateAsync(client, "k1", nhom)).GetProperty("key").Text("id");
        for (var i = 2; i <= 10; i++) await CreateAsync(client, $"k{i}", nhom);

        await (await client.PostAsJsonAsync($"{Portal}/keys", new { name = "k11", project_id = nhom }))
            .AssertError(HttpStatusCode.Conflict, "key_limit_reached");
        await CreateAsync(client, "khac", await ProjectIdAsync("Dự án mặc định"));

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Portal}/keys/{first}")).StatusCode);
        await CreateAsync(client, "k11", nhom);
    }

    [Fact]
    public async Task Create_ParallelRequests_DoNotExceedLimit()
    {
        var client = Factory().PortalClient(Db);
        var nhom = await ProjectIdAsync("Nhóm 1.2");
        var replies = await Task.WhenAll(Enumerable.Range(1, 15)
            .Select(i => client.PostAsJsonAsync($"{Portal}/keys", new { name = $"k{i}", project_id = nhom })));
        Assert.Equal(10, replies.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(5, replies.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task List_FiltersByProject_AndHidesRevoked()
    {
        var client = Factory().PortalClient(Db);
        var nhom = await ProjectIdAsync("Nhóm 1.2");
        var revoked = (await CreateAsync(client, "a", nhom)).GetProperty("key").Text("id");
        var kept = (await CreateAsync(client, "b", nhom)).GetProperty("key").Text("id");
        await CreateAsync(client, "c", await ProjectIdAsync("Dự án mặc định"));
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Portal}/keys/{revoked}")).StatusCode);

        var filtered = await (await client.GetAsync($"{Portal}/keys?project_id={nhom}")).JsonOf();
        Assert.Equal([kept], filtered.EnumerateArray().Select(k => k.Text("id")));
        var all = await (await client.GetAsync($"{Portal}/keys")).JsonOf();
        Assert.Equal(["c", "b"], all.EnumerateArray().Select(k => k.Text("name"))); // mới nhất trước
    }

    // Web cần cả khóa đã thu hồi để giữ màu từng khóa cố định trên biểu đồ Usage
    [Fact]
    public async Task List_IncludeRevoked_ReturnsRevokedKeysToo()
    {
        var client = Factory().PortalClient(Db);
        var nhom = await ProjectIdAsync("Nhóm 1.2");
        var revoked = (await CreateAsync(client, "a", nhom)).GetProperty("key").Text("id");
        await CreateAsync(client, "b", nhom);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Portal}/keys/{revoked}")).StatusCode);

        var all = await (await client.GetAsync($"{Portal}/keys?include_revoked=true")).JsonOf();
        Assert.Equal(["b", "a"], all.EnumerateArray().Select(k => k.Text("name")));
        Assert.Equal([JsonValueKind.Null, JsonValueKind.String], all.EnumerateArray().Select(k => k.GetProperty("revoked_at").ValueKind));
    }

    [Fact]
    public async Task Rename_ChangesName()
    {
        var client = Factory().PortalClient(Db);
        var nhom = await ProjectIdAsync("Nhóm 1.2");
        var id = (await CreateAsync(client, "cu", nhom)).GetProperty("key").Text("id");

        var renamed = await (await client.PatchAsJsonAsync($"{Portal}/keys/{id}", new { name = " moi " })).JsonOf();
        Assert.Equal("moi", renamed.Text("name"));
        await (await client.PatchAsJsonAsync($"{Portal}/keys/{id}", new { name = "" })).AssertError(HttpStatusCode.BadRequest, "bad_request");

        await client.DeleteAsync($"{Portal}/keys/{id}");
        await (await client.PatchAsJsonAsync($"{Portal}/keys/{id}", new { name = "x" })).AssertError(HttpStatusCode.NotFound, "not_found");
        await (await client.PatchAsJsonAsync($"{Portal}/keys/{Guid.NewGuid()}", new { name = "x" })).AssertError(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task RevokedKey_IsRejectedOnNextRequest()
    {
        var factory = Factory();
        var portal = factory.PortalClient(Db);
        var created = await CreateAsync(portal, "k", await ProjectIdAsync("Nhóm 1.2"));
        var api = factory.Client(created.Text("secret"));
        var id = created.GetProperty("key").Text("id");

        await (await api.GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.NotFound, "not_found");
        Assert.Equal(HttpStatusCode.NoContent, (await portal.DeleteAsync($"{Portal}/keys/{id}")).StatusCode);
        await (await api.GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.Unauthorized, "unauthorized");
        await (await portal.DeleteAsync($"{Portal}/keys/{id}")).AssertError(HttpStatusCode.NotFound, "not_found");
    }
}
