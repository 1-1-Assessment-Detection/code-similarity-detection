using System.Net;
using System.Net.Http.Json;
using CodeSimilarity.Api.Scanning;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CodeSimilarity.Api.Tests;

/// <summary>Only requests that are rejected before touching the database, so no PostgreSQL is needed.</summary>
public class ScansApiTests : IDisposable
{
    private const string Key = "test-key";
    private const string Path = "/api/v1/similarity/scans";

    private readonly WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=unused");
            builder.UseSetting("Api:Key", Key);
            builder.ConfigureTestServices(services => services.Remove(services.Single(
                x => x.ServiceType == typeof(IHostedService) && x.ImplementationType == typeof(ScanWorker))));
        });

    [Theory]
    [InlineData(null)]
    [InlineData("wrong")]
    public async Task RejectsMissingOrWrongKey(string? key)
    {
        var client = CreateClient(key);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(Path, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{Path}/scan_x")).StatusCode);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"assignment_id":"BT01","language":"python","submissions":[]}""")]
    [InlineData("""{"assignment_id":"BT01","language":"java","submissions":[{"submission_id":"1","student_id":"S","source_code":""}]}""")]
    [InlineData("""{"assignment_id":"BT01","language":"python","submissions":[null]}""")]
    [InlineData("""{"assignment_id":"BT01","language":"python","submissions":[{"submission_id":"1","student_id":"S"}]}""")]
    [InlineData("""{"assignment_id":"BT01","language":"python","submissions":[{"submission_id":"1","student_id":"S","source_code":""},{"submission_id":"1","student_id":"T","source_code":""}]}""")]
    [InlineData("""{"assignment_id":"BT01","language":"python","submissions":[{"submission_id":"1","student_id":"S","source_code":"\u0000"}]}""")]
    public async Task RejectsInvalidBody(string json)
    {
        var response = await CreateClient(Key).PostAsync(Path,
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RejectsNonJsonContent()
    {
        var response = await CreateClient(Key).PostAsync(Path, new StringContent("x"));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    public void Dispose() => factory.Dispose();

    private HttpClient CreateClient(string? key)
    {
        var client = factory.CreateClient();
        if (key is not null)
        {
            client.DefaultRequestHeaders.Add("X-API-Key", key);
        }

        return client;
    }
}
