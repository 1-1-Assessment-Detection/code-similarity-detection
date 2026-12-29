using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services.Portal;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Tests;

/// <summary>API quản lý khóa của trang nhà phát triển (/api/v1/portal).</summary>
public class PortalKeysTests(PostgresFixture pg) : ApiTestBase(pg)
{
    private const string Portal = "/api/v1/portal";

    private static async Task<JsonElement> CreateAsync(HttpClient client, string name) =>
        await (await client.PostAsJsonAsync($"{Portal}/keys", new { name })).JsonOf(HttpStatusCode.Created);

    private static async Task<string> CreateIdAsync(HttpClient client, string name) =>
        (await CreateAsync(client, name)).GetProperty("key").Text("id");

    private static async Task<IEnumerable<string>> NamesAsync(HttpClient client, string query = "") =>
        (await (await client.GetAsync($"{Portal}/keys{query}")).JsonOf()).EnumerateArray().Select(k => k.Text("name"));

    [Fact]
    public async Task Create_ReturnsSecretOnce_AndStoresOnlyHash()
    {
        var owner = Db.SeedUser();
        var client = Factory().PortalClient(owner);
        var json = await CreateAsync(client, "  nhom-1.2-staging  ");

        var secret = json.Text("secret");
        var key = json.GetProperty("key");
        Assert.Matches(new Regex("^csd-[0-9a-f]{32}$"), secret);
        Assert.Equal("nhom-1.2-staging", key.Text("name"));
        Assert.Equal(secret[..8] + "•••••" + secret[^4..], key.Text("masked_key"));
        Assert.Equal(["created_at", "id", "last_used_at", "masked_key", "name", "public_id", "revoked_at"], key.Keys());
        Assert.Equal(JsonValueKind.Null, key.GetProperty("last_used_at").ValueKind);

        await using var ctx = Db.Context();
        var stored = await ctx.ApiKeys.SingleAsync();
        Assert.Equal(owner.Id, stored.UserId);
        Assert.Equal(ApiKeys.Hash(secret), stored.KeyHash);
        Assert.DoesNotContain(secret, new[] { stored.Name, stored.PublicId, stored.KeyHash, stored.Prefix, stored.Last4 });

        var list = await (await client.GetAsync($"{Portal}/keys")).JsonOf();
        Assert.DoesNotContain(secret, list.GetRawText());
    }

    [Fact]
    public async Task Create_KeyWorksForScans()
    {
        var factory = Factory();
        var secret = (await CreateAsync(factory.PortalClient(Db), "k")).Text("secret");
        await (await factory.Client(secret).GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task Create_RejectsBadName()
    {
        var client = Factory().PortalClient(Db);
        foreach (var name in new[] { "", "   ", new string('x', 101) })
            await (await client.PostAsJsonAsync($"{Portal}/keys", new { name })).AssertError(HttpStatusCode.BadRequest, "bad_request");
        await using var ctx = Db.Context();
        Assert.Equal(0, await ctx.ApiKeys.CountAsync());
    }

    // Tối đa 10 khóa còn hiệu lực mỗi tài khoản; khóa đã thu hồi và khóa của người khác không tính
    [Fact]
    public async Task Create_StopsAtLimit_UntilAKeyIsRevoked()
    {
        var factory = Factory();
        var client = factory.PortalClient(Db);
        var first = await CreateIdAsync(client, "k1");
        for (var i = 2; i <= 10; i++) await CreateAsync(client, $"k{i}");

        await (await client.PostAsJsonAsync($"{Portal}/keys", new { name = "k11" }))
            .AssertError(HttpStatusCode.Conflict, "key_limit_reached");
        await CreateAsync(factory.PortalClient(Db), "cua-nguoi-khac");

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Portal}/keys/{first}")).StatusCode);
        await CreateAsync(client, "k11");
    }

    [Fact]
    public async Task Create_ParallelRequests_DoNotExceedLimit()
    {
        var client = Factory().PortalClient(Db);
        var replies = await Task.WhenAll(Enumerable.Range(1, 15)
            .Select(i => client.PostAsJsonAsync($"{Portal}/keys", new { name = $"k{i}" })));
        Assert.Equal(10, replies.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(5, replies.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData(UserRoles.Developer)]
    [InlineData(UserRoles.Admin)]
    public async Task OtherAccount_CannotSeeRenameOrRevoke(string otherRole)
    {
        var factory = Factory();
        var owner = factory.PortalClient(Db);
        var other = factory.PortalClient(Db, otherRole);
        var id = await CreateIdAsync(owner, "cua-toi");
        await Db.SeedKeyAsync("khong-chu");

        Assert.Empty(await NamesAsync(other, "?include_revoked=true"));
        await (await other.PatchAsJsonAsync($"{Portal}/keys/{id}", new { name = "x" })).AssertError(HttpStatusCode.NotFound, "not_found");
        await (await other.DeleteAsync($"{Portal}/keys/{id}")).AssertError(HttpStatusCode.NotFound, "not_found");
        Assert.Equal(["cua-toi"], await NamesAsync(owner));
    }

    [Fact]
    public async Task List_NewestFirst_AndHidesRevoked()
    {
        var client = Factory().PortalClient(Db);
        var revoked = await CreateIdAsync(client, "a");
        await CreateAsync(client, "b");
        await CreateAsync(client, "c");
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Portal}/keys/{revoked}")).StatusCode);

        Assert.Equal(["c", "b"], await NamesAsync(client));
    }

    // Web cần cả khóa đã thu hồi để giữ màu từng khóa cố định trên biểu đồ Usage
    [Fact]
    public async Task List_IncludeRevoked_ReturnsRevokedKeysToo()
    {
        var client = Factory().PortalClient(Db);
        var revoked = await CreateIdAsync(client, "a");
        await CreateAsync(client, "b");
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Portal}/keys/{revoked}")).StatusCode);

        var all = await (await client.GetAsync($"{Portal}/keys?include_revoked=true")).JsonOf();
        Assert.Equal(["b", "a"], all.EnumerateArray().Select(k => k.Text("name")));
        Assert.Equal([JsonValueKind.Null, JsonValueKind.String], all.EnumerateArray().Select(k => k.GetProperty("revoked_at").ValueKind));
    }

    [Fact]
    public async Task Rename_ChangesName()
    {
        var client = Factory().PortalClient(Db);
        var id = await CreateIdAsync(client, "cu");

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
        var created = await CreateAsync(portal, "k");
        var api = factory.Client(created.Text("secret"));
        var id = created.GetProperty("key").Text("id");

        await (await api.GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.NotFound, "not_found");
        Assert.Equal(HttpStatusCode.NoContent, (await portal.DeleteAsync($"{Portal}/keys/{id}")).StatusCode);
        await (await api.GetAsync($"{Data.Base}/scans/scan_khongco")).AssertError(HttpStatusCode.Unauthorized, "unauthorized");
        await (await portal.DeleteAsync($"{Portal}/keys/{id}")).AssertError(HttpStatusCode.NotFound, "not_found");
    }
}
