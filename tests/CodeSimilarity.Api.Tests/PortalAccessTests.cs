using System.Net;
using System.Net.Http.Json;
using CodeSimilarity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Tests;

/// <summary>Ai được vào /api/v1/portal: đăng nhập Google và role developer hoặc admin.</summary>
public class PortalAccessTests(PostgresFixture pg) : ApiTestBase(pg)
{
    private const string Portal = "/api/v1/portal";

    [Theory]
    [InlineData("me")]
    [InlineData("projects")]
    [InlineData("keys")]
    [InlineData("usage")]
    [InlineData("requests")]
    public async Task Anonymous_IsUnauthorized_EvenWithApiKey(string path)
    {
        await (await Factory().Client().GetAsync($"{Portal}/{path}")).AssertError(HttpStatusCode.Unauthorized, "unauthorized");
    }

    [Theory]
    [InlineData(UserRoles.Developer)]
    [InlineData(UserRoles.Admin)]
    public async Task DeveloperAndAdmin_AreAllowed(string role)
    {
        var me = await (await Factory().PortalClient(Db, role).GetAsync($"{Portal}/me")).JsonOf();
        Assert.Equal(["email", "id", "name"], me.Keys());
    }

    [Fact]
    public async Task PlainUser_IsForbidden_AndCannotCreateKeys()
    {
        var client = Factory().PortalClient(Db, UserRoles.User);

        await (await client.GetAsync($"{Portal}/keys")).AssertError(HttpStatusCode.Forbidden, "forbidden");
        await (await client.PostAsJsonAsync($"{Portal}/keys", new { name = "k", project_id = Guid.NewGuid() }))
            .AssertError(HttpStatusCode.Forbidden, "forbidden");
    }

    [Fact]
    public async Task PasswordSession_IsUnauthorized()
    {
        var client = Factory().PortalClient(Db, UserRoles.Developer, google: false);

        await (await client.GetAsync($"{Portal}/me")).AssertError(HttpStatusCode.Unauthorized, "unauthorized");
    }

    [Fact]
    public async Task RoleChangedInDatabase_AppliesWithoutSigningInAgain()
    {
        var client = Factory().PortalClient(Db, UserRoles.User);
        await (await client.GetAsync($"{Portal}/me")).AssertError(HttpStatusCode.Forbidden, "forbidden");

        await using (var ctx = Db.Context())
            await ctx.Users.ExecuteUpdateAsync(u => u.SetProperty(x => x.Role, UserRoles.Developer));

        await (await client.GetAsync($"{Portal}/me")).JsonOf();
    }
}
