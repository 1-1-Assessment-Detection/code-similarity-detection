using System.Net;
using System.Text.Json;
using CodeSimilarity.Api.Scanning;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CodeSimilarity.Api.Tests;

/// <summary>Swagger is only served in Development; generating the document reflects over every endpoint.</summary>
public class SwaggerTests : IDisposable
{
    private readonly WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=unused");
            builder.UseSetting("Api:Key", "test-key");
            builder.ConfigureTestServices(services => services.Remove(services.Single(
                x => x.ServiceType == typeof(IHostedService) && x.ImplementationType == typeof(ScanWorker))));
        });

    [Fact]
    public async Task DescribesBothApis()
    {
        var response = await factory.CreateClient().GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = document.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/v1/similarity/scans", out _));
        Assert.True(paths.TryGetProperty("/api/v1/web/scans/{scanId}/pairs/{pairId}", out _));
    }

    public void Dispose() => factory.Dispose();
}
