using System.IO.Compression;
using System.Net;
using System.Text;
using CodeSimilarity.Api.Scanning;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CodeSimilarity.Api.Tests;

/// <summary>Only requests that are rejected before touching the database, so no PostgreSQL is needed.</summary>
public class WebScansApiTests : IDisposable
{
    private const string Key = "test-key";
    private const string Path = "/api/v1/web/scans";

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

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{Path}/scan_x")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{Path}/scan_x/pairs/{Guid.Empty}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync(Path, Form("BT01", "python", Zip(("a.py", "1"))))).StatusCode);
    }

    public static TheoryData<string?, string?, string?, byte[]?> InvalidUploads => new()
    {
        { null, "python", "a.zip", Zip(("a.py", "1")) },
        { new string('x', 65), "python", "a.zip", Zip(("a.py", "1")) },
        { "BT01", "java", "a.zip", Zip(("a.py", "1")) },
        { "BT01", "python", null, null },
        { "BT01", "python", "a.rar", Zip(("a.py", "1")) },
        { "BT01", "python", "a.zip", Encoding.UTF8.GetBytes("not a zip") },
        { "BT01", "cpp", "a.zip", Zip(("a.py", "1")) },
        { "BT01", "python", "a.zip", Zip(("folder/", null)) }
    };

    [Theory]
    [MemberData(nameof(InvalidUploads))]
    public async Task RejectsInvalidUpload(string? assignmentId, string? language, string? fileName, byte[]? content)
    {
        var response = await CreateClient(Key).PostAsync(Path, Form(assignmentId, language, content, fileName));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ReadsTheUploadedFile()
    {
        var response = await CreateClient(Key).PostAsync(Path, Form("BT01", "python", Encoding.UTF8.GetBytes("not a zip")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("The file is not a valid zip archive.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RejectsJsonUpload()
    {
        var response = await CreateClient(Key).PostAsync(Path,
            new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    public void Dispose() => factory.Dispose();

    private static MultipartFormDataContent Form(string? assignmentId, string? language, byte[]? content, string? fileName = "a.zip")
    {
        var form = new MultipartFormDataContent();
        if (assignmentId is not null)
        {
            form.Add(new StringContent(assignmentId), "assignment_id");
        }

        if (language is not null)
        {
            form.Add(new StringContent(language), "language");
        }

        if (content is not null && fileName is not null)
        {
            form.Add(new ByteArrayContent(content), "file", fileName);
        }

        return form;
    }

    private static byte[] Zip(params (string Name, string? Content)[] entries)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                var entry = zip.CreateEntry(name);
                if (content is not null)
                {
                    using var output = new StreamWriter(entry.Open());
                    output.Write(content);
                }
            }
        }

        return stream.ToArray();
    }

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
