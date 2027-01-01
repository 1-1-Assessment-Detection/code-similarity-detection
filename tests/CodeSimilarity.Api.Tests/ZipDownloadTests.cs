using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Amazon.Runtime;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CodeSimilarity.Api.Tests;

/// <summary>R2 giả: giữ file trong bộ nhớ và trả lời theo giao thức S3, nên mã gọi R2 thật vẫn chạy mà không cần mạng.</summary>
public sealed class FakeR2 : HttpMessageHandler
{
    private sealed class ClientFactory(FakeR2 r2) : HttpClientFactory
    {
        public override HttpClient CreateHttpClient(IClientConfig config) => new(r2, disposeHandler: false);
    }

    public ConcurrentDictionary<string, byte[]> Files { get; } = new();
    public bool Down { get; set; }

    public void Register(IServiceCollection services) => services.AddSingleton(new R2Storage(
        new R2Options { AccountId = "test", AccessKeyId = "test", SecretAccessKey = "test", Bucket = "bucket" }, new ClientFactory(this)));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        // SDK đặt tên bucket ở tên miền, nên đường dẫn chính là tên file
        var key = request.RequestUri!.AbsolutePath.Trim('/');
        if (Down) return Xml(HttpStatusCode.InternalServerError, "<Error><Code>InternalError</Code></Error>");
        if (request.Method == HttpMethod.Put)
        {
            Files[key] = await request.Content!.ReadAsByteArrayAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
        if (key == "") return Xml(HttpStatusCode.OK, "<ListBucketResult><IsTruncated>false</IsTruncated></ListBucketResult>");
        return Files.TryGetValue(key, out var file)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(file) }
            : Xml(HttpStatusCode.NotFound, "<Error><Code>NoSuchKey</Code></Error>");
    }

    private static HttpResponseMessage Xml(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/xml") };
}

/// <summary>U05: tải lại ZIP gốc.</summary>
public class ZipDownloadTests(PostgresFixture pg) : UploadTestBase(pg)
{
    private readonly FakeR2 _r2 = new();

    private ApiFactory FactoryWithR2() => Factory(services: _r2.Register);

    private static string Url(string scanId) => $"{Data.Base}/analyze/{scanId}/zip";

    private static async Task<string> UploadNamedAsync(HttpClient client, byte[] zip, string fileName = "BT01.zip") =>
        (await (await client.PostAsync($"{Data.Base}/analyze", Data.Upload(zip, fileName: fileName))).JsonOf()).Text("scan_id");

    private static async Task AssertNotFound(HttpResponseMessage response, string message)
    {
        var json = await response.JsonOf(HttpStatusCode.NotFound);
        Assert.Equal("not_found", json.Text("error"));
        Assert.Contains(message, json.Text("message"));
    }

    [Fact]
    public async Task Owner_GetsOriginalBytes_WithVietnameseName()
    {
        var client = FactoryWithR2().Client();
        await client.LoginAsync(Db);
        var original = ClassZip();
        var id = await UploadNamedAsync(client, original, "Bài tập 02 - Đệ quy.zip");

        var response = await client.GetAsync(Url(id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var headers = response.Content.Headers;
        Assert.Equal("application/zip", headers.ContentType?.MediaType);
        Assert.Equal(("attachment", "Bài tập 02 - Đệ quy.zip"), (headers.ContentDisposition?.DispositionType, headers.ContentDisposition?.FileNameStar));
        Assert.Equal(original.Length, headers.ContentLength);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var downloaded = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal(Convert.ToHexString(SHA256.HashData(original)), Convert.ToHexString(SHA256.HashData(downloaded)));
    }

    [Fact]
    public async Task OwnedScan_IsHiddenFromGuestsAndOtherAccounts()
    {
        var factory = FactoryWithR2();
        var owner = factory.Client();
        await owner.LoginAsync(Db);
        var id = await UploadNamedAsync(owner, ClassZip());
        var other = factory.Client();
        await other.LoginAsync(Db, "gv.khac@example.com");

        await AssertNotFound(await factory.Client().GetAsync(Url(id)), "scan_id");
        await AssertNotFound(await other.GetAsync(Url(id)), "scan_id");
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(Url(id))).StatusCode);
    }

    [Fact]
    public async Task GuestScan_OpensForAnyoneWithTheId_ButNeedsApiKey()
    {
        var factory = FactoryWithR2();
        var id = await UploadNamedAsync(factory.Client(), ClassZip());

        Assert.Equal(HttpStatusCode.OK, (await factory.Client().GetAsync(Url(id))).StatusCode);
        await (await factory.Client(key: null).GetAsync(Url(id))).AssertError(HttpStatusCode.Unauthorized, "unauthorized");
        await (await factory.Client("sai-khoa").GetAsync(Url(id))).AssertError(HttpStatusCode.Unauthorized, "unauthorized");
    }

    [Fact]
    public async Task UnknownScan_LostFile_AndApiScan_Return404()
    {
        var client = FactoryWithR2().Client();
        var lost = await UploadNamedAsync(client, ClassZip());
        Assert.True(_r2.Files.TryRemove($"scans/{lost}.zip", out _));
        var api = Data.Scan(ScanStatus.Done);
        await Db.SaveAsync(api);

        await AssertNotFound(await client.GetAsync(Url("scan_khong_co")), "scan_id");
        await AssertNotFound(await client.GetAsync(Url(lost)), "không có tệp ZIP");
        await AssertNotFound(await client.GetAsync(Url(api.PublicId)), "không có tệp ZIP");
    }

    [Fact]
    public async Task WithoutR2_Returns404()
    {
        var client = Factory().Client();
        var id = await UploadNamedAsync(client, ClassZip());

        await AssertNotFound(await client.GetAsync(Url(id)), "không có tệp ZIP");
    }

    [Fact]
    public async Task R2Down_Returns503_AndLogs()
    {
        var factory = FactoryWithR2();
        var client = factory.Client();
        var id = await UploadNamedAsync(client, ClassZip());
        _r2.Down = true;

        await (await client.GetAsync(Url(id))).AssertError(HttpStatusCode.ServiceUnavailable, "service_unavailable");
        Assert.True(factory.Logs.Contains($"Không đọc được file zip của {id}"));
    }
}
