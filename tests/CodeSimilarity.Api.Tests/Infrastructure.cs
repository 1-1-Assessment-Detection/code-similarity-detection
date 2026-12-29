using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services;
using CodeSimilarity.Api.Services.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CodeSimilarity.Api.Tests;

/// <summary>Gom log để kiểm tra.</summary>
public sealed class LogSink : ILoggerProvider, ILogger
{
    private readonly ConcurrentQueue<(LogLevel Level, string Message)> _entries = new();
    public IReadOnlyCollection<(LogLevel Level, string Message)> Entries => _entries;
    public bool Contains(string text) => _entries.Any(e => e.Message.Contains(text));

    public ILogger CreateLogger(string categoryName) => this;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (IsEnabled(logLevel)) _entries.Enqueue((logLevel, formatter(state, exception)));
    }
    public void Dispose() { }
}

/// <summary>AI giả: trả lời theo hàm truyền vào, không gọi mạng.</summary>
public sealed class StubAi(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    public int Calls;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Interlocked.Increment(ref Calls);
        return respond(ct);
    }

    public static HttpResponseMessage Content(string content) => new(HttpStatusCode.OK)
    {
        Content = JsonContent.Create(new { choices = new[] { new { message = new { role = "assistant", content } } } }),
    };
}

/// <summary>
/// Chạy API thật với cấu hình riêng. Content root trỏ vào thư mục tạm, nên Program.cs chỉ đọc file cấu hình do test ghi,
/// không đụng appsettings của dự án (DB phát triển, khóa AI thật).
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string Key = "test-api-key";

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("csd-api-test-");
    private readonly string _environment;
    private readonly bool _runWorker;
    private readonly Action<IServiceCollection>? _services;

    public LogSink Logs { get; } = new();

    public ApiFactory(string connectionString, bool runWorker = false, string apiKey = Key, string aiKey = "",
        string environment = "Testing", string? reportBaseUrl = null, Action<IServiceCollection>? services = null)
    {
        _environment = environment;
        _runWorker = runWorker;
        _services = services;
        Directory.CreateDirectory(Path.Combine(_root.FullName, "app"));
        var settings = new Dictionary<string, object?>
        {
            ["ConnectionStrings"] = new { DefaultConnection = connectionString },
            ["CSD-API-KEY"] = new { Key = apiKey },
            ["AIProvider"] = new Dictionary<string, string> { ["ApiKey"] = aiKey, ["BaseUrl"] = "https://ai.test/v1", ["Model"] = "test-model" },
        };
        if (reportBaseUrl != null) settings["ReportBaseUrl"] = reportBaseUrl;
        File.WriteAllText(Path.Combine(_root.FullName, $"appsettings.{environment}.json"), JsonSerializer.Serialize(settings));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.UseContentRoot(Path.Combine(_root.FullName, "app"));
        builder.ConfigureLogging(l => l.ClearProviders().AddProvider(Logs));
        builder.ConfigureTestServices(services =>
        {
            // Mặc định tắt worker để quan sát được trạng thái processing và nội dung hàng đợi
            if (!_runWorker)
            {
                var worker = services.Single(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(ScanWorker));
                services.Remove(worker);
            }
            _services?.Invoke(services);
        });
    }

    /// <summary>Client gửi sẵn X-API-Key đúng.</summary>
    public HttpClient Client(string? key = Key)
    {
        var client = CreateClient();
        if (key != null) client.DefaultRequestHeaders.Add("X-API-Key", key);
        return client;
    }

    public ScanQueue Queue => Services.GetRequiredService<ScanQueue>();

    /// <summary>Đọc hết những gì đang nằm trong hàng đợi (chỉ dùng khi worker tắt).</summary>
    public async Task<List<Guid>> DrainQueueAsync()
    {
        var ids = new List<Guid>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        try { await foreach (var id in Queue.ReadAllAsync(timeout.Token)) ids.Add(id); }
        catch (OperationCanceledException) { }
        return ids;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        try { _root.Delete(recursive: true); }
        catch (IOException) { }
    }
}

/// <summary>Lớp cha: mỗi test có một database riêng và một host riêng.</summary>
[Collection(PostgresCollection.Name)]
public abstract class ApiTestBase(PostgresFixture pg) : IAsyncLifetime
{
    private readonly List<ApiFactory> _factories = [];
    protected TestDatabase Db { get; private set; } = null!;

    public async Task InitializeAsync() => Db = await pg.CreateDatabaseAsync();

    public async Task DisposeAsync()
    {
        foreach (var f in _factories) await f.DisposeAsync();
        await Db.DisposeAsync();
    }

    protected ApiFactory Factory(bool runWorker = false, string apiKey = ApiFactory.Key, string aiKey = "",
        string environment = "Testing", string? reportBaseUrl = null, string? connectionString = null,
        Action<IServiceCollection>? services = null)
    {
        var factory = new ApiFactory(connectionString ?? Db.ConnectionString, runWorker, apiKey, aiKey, environment, reportBaseUrl, services);
        _factories.Add(factory);
        return factory;
    }

    /// <summary>Host chạy Kestrel thật, để kiểm tra giới hạn request và mã 500.</summary>
    protected ApiFactory KestrelFactory()
    {
        var factory = Factory();
        factory.UseKestrel(0);
        factory.StartServer();
        return factory;
    }
}

internal static class Data
{
    public const string Sum =
        "def total(values):\n    result = 0\n    for v in values:\n        if v > 0:\n            result += v\n    return result\n";

    public const string SumRenamed =
        "def acc(items):\n    s = 0\n    for x in items:\n        if x > 0:\n            s += x\n    return s\n";

    public const string SumPlus = Sum + "print(total([1, 2, 3]))\nprint(total([4]))\n";

    public const string Unrelated = "class Node:\n    pass\n\nimport os\nprint(os.getcwd())\n";

    public const string CppSum =
        "int total(int* v, int n) {\n  int r = 0;\n  for (int i = 0; i < n; i++) {\n    if (v[i] > 0) r += v[i];\n  }\n  return r;\n}\n";

    public const string Base = "/api/v1/similarity";

    public static object ScanBody(string language = "python", string? template = null, params (string Id, string Code)[] submissions) => new
    {
        assignment_id = "BT01",
        language,
        template_code = template,
        submissions = submissions.Select(s => new { submission_id = s.Id, student_id = "SV-" + s.Id, source_code = s.Code }),
    };

    public static byte[] Zip(params (string Name, string Content)[] files) =>
        ZipBytes(files.Select(f => (f.Name, Encoding.UTF8.GetBytes(f.Content))).ToArray());

    public static byte[] ZipBytes(params (string Name, byte[] Content)[] files)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in files)
            {
                using var entry = zip.CreateEntry(name).Open();
                entry.Write(content);
            }
        }
        return buffer.ToArray();
    }

    public static MultipartFormDataContent Upload(byte[] zip, string? minSimilarity = null, string fileName = "BT01.zip")
    {
        var file = new ByteArrayContent(zip);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        var form = new MultipartFormDataContent { { file, "file", fileName } };
        if (minSimilarity != null) form.Add(new StringContent(minSimilarity), "min_similarity");
        return form;
    }

    public static async Task<JsonElement> JsonOf(this HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Mong {(int)expected}, nhận {(int)response.StatusCode}: {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    public static async Task AssertError(this HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var json = await response.JsonOf(status);
        Assert.Equal(code, json.GetProperty("error").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("message").GetString()));
    }

    public static string Text(this JsonElement e, string name) => e.GetProperty(name).GetString()!;

    public static string[] Keys(this JsonElement e) => e.EnumerateObject().Select(p => p.Name).Order().ToArray();

    // ---- Dữ liệu gieo thẳng vào DB ----

    public static Scan Scan(ScanStatus status = ScanStatus.Processing, ScanSource source = ScanSource.Api,
        ScanLanguage language = ScanLanguage.Python) => new()
    {
        Id = Guid.NewGuid(),
        PublicId = "scan_" + Guid.NewGuid().ToString("N")[..12],
        Source = source,
        Language = language,
        Status = status,
        AssignmentId = "BT01",
        CreatedAt = DateTimeOffset.UtcNow,
    };

    public static Submission AddSubmission(this Scan scan, string id, string code = Sum, Guid? guid = null)
    {
        var sub = new Submission
        {
            Id = guid ?? Guid.NewGuid(),
            ScanId = scan.Id,
            ExternalId = id,
            StudentId = "SV-" + id,
            SourceCode = code,
            LineCount = code.Split('\n').Length,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        scan.Submissions.Add(sub);
        return sub;
    }

    public static PairMatch AddPair(this Scan scan, Submission a, Submission b, decimal score,
        RiskLevel? risk = null, string? explanation = null, string segments = "[]")
    {
        if (string.CompareOrdinal(a.Id.ToString(), b.Id.ToString()) > 0) (a, b) = (b, a);
        var pair = new PairMatch
        {
            Id = Guid.NewGuid(),
            ScanId = scan.Id,
            SubmissionAId = a.Id,
            SubmissionBId = b.Id,
            Layer1Score = score,
            RiskLevel = risk,
            AiExplanation = explanation,
            Segments = segments,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
        scan.PairMatches.Add(pair);
        return pair;
    }

    public static async Task SaveAsync(this TestDatabase db, params Scan[] scans)
    {
        await using var ctx = db.Context();
        ctx.Scans.AddRange(scans);
        await ctx.SaveChangesAsync();
    }

    /// <summary>Tạo một giảng viên đã xác thực rồi đăng nhập client này. Gọi trước mọi request khác của client.</summary>
    public static async Task<Guid> LoginAsync(this HttpClient client, TestDatabase db, string email = "gv@example.com")
    {
        const string password = "mat-khau-test-123";
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            EmailVerified = true,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, 4),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        await using (var ctx = db.Context())
        {
            ctx.Users.Add(user);
            await ctx.SaveChangesAsync();
        }
        // Ngoài môi trường Development cookie phiên chỉ gửi qua https
        client.BaseAddress = new Uri("https://localhost");
        await (await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password })).JsonOf();
        return user.Id;
    }

    /// <summary>Gieo một tài khoản đã xác thực với role cho trước.</summary>
    public static User SeedUser(this TestDatabase db, string role = UserRoles.Developer)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = $"{Guid.NewGuid():N}@example.com",
            EmailVerified = true,
            CreatedAt = DateTimeOffset.UtcNow,
            Role = role,
        };
        using var ctx = db.Context();
        ctx.Users.Add(user);
        ctx.SaveChanges();
        return user;
    }

    /// <summary>Client đã có phiên đăng nhập của một tài khoản mới với role cho trước.</summary>
    public static HttpClient PortalClient(this ApiFactory factory, TestDatabase db,
        string role = UserRoles.Developer, bool google = true) => factory.PortalClient(db.SeedUser(role), google);

    /// <summary>
    /// Client đã có phiên đăng nhập của tài khoản này. Test không gọi được Google,
    /// nên cookie phiên được tạo thẳng bằng khóa mã hóa của chính host đang chạy.
    /// </summary>
    public static HttpClient PortalClient(this ApiFactory factory, User user, bool google = true)
    {
        var client = factory.Client(null);
        client.BaseAddress = new Uri("https://localhost");
        var cookie = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var ticket = new AuthenticationTicket(Session.Principal(user, google), CookieAuthenticationDefaults.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("Cookie", $"{cookie.Cookie.Name}={cookie.TicketDataFormat.Protect(ticket)}");
        return client;
    }

    /// <summary>Đợi đến khi điều kiện đúng, có thời hạn.</summary>
    public static async Task WaitUntilAsync(Func<Task<bool>> condition, string what, int seconds = 30)
    {
        var deadline = DateTime.UtcNow.AddSeconds(seconds);
        while (!await condition())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("Quá thời hạn chờ: " + what);
            await Task.Delay(50);
        }
    }
}
