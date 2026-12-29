using System.Net;
using System.Text;
using System.Text.Json;
using CodeSimilarity.Api.Models;
using Microsoft.Extensions.DependencyInjection;

namespace CodeSimilarity.Api.Tests;

/// <summary>Đồng hồ cố định cho test.</summary>
public sealed class FixedTime(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

/// <summary>GET /api/v1/portal/usage. Giờ cố định 2026-12-24 05:00 UTC = 12:00 giờ Việt Nam.</summary>
public class PortalUsageTests(PostgresFixture pg) : ApiTestBase(pg)
{
    private const string Create = "POST /api/v1/similarity/scans";
    private const string Get = "GET /api/v1/similarity/scans/{scanId}";
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 5, 0, 0, TimeSpan.Zero);

    private User? _me;
    // Người xem mặc định là admin để thấy cả lượt gọi của khóa cấu hình
    private User Me => _me ??= Db.SeedUser(UserRoles.Admin);

    private HttpClient Client(User? viewer = null) =>
        Factory(services: s => s.AddSingleton<TimeProvider>(new FixedTime(Now))).PortalClient(viewer ?? Me);

    private async Task<JsonElement> UsageAsync(string query = "", User? viewer = null) =>
        await (await Client(viewer).GetAsync($"/api/v1/portal/usage{query}")).JsonOf();

    private async Task RequestsAsync(params (Guid? Key, string Endpoint, int Status, DateTimeOffset At)[] rows)
    {
        await using var ctx = Db.Context();
        ctx.ApiRequests.AddRange(rows.Select(r => new ApiRequest
        {
            ApiKeyId = r.Key, Method = r.Endpoint.Split(' ')[0], Endpoint = r.Endpoint, StatusCode = r.Status, CreatedAt = r.At,
        }));
        await ctx.SaveChangesAsync();
    }

    private async Task ScanAsync(Guid? key, ScanStatus status, int submissions, string? pipelineConfig, DateTimeOffset at)
    {
        var scan = Data.Scan(status);
        scan.ApiKeyId = key;
        scan.CreatedAt = at;
        scan.PipelineConfig = pipelineConfig;
        for (var i = 0; i < submissions; i++) scan.AddSubmission($"s{i}");
        await Db.SaveAsync(scan);
    }

    private static string Tokens(int prompt, int completion) =>
        $$$"""{"ai_usage":{"request_count":1,"prompt_tokens":{{{prompt}}},"completion_tokens":{{{completion}}},"duration_ms":5}}""";

    private static int Sum(JsonElement series, string group) =>
        series.EnumerateArray().Sum(b => b.GetProperty(group).EnumerateObject().Sum(p => p.Value.GetInt32()));

    [Fact]
    public async Task Totals_CountRequestsSubmissionsAndTokens()
    {
        var (_, key) = await Db.SeedKeyAsync(owner: Me);
        await RequestsAsync((key.Id, Create, 202, Now.AddHours(-1)), (key.Id, Create, 202, Now.AddHours(-2)),
            (key.Id, Get, 404, Now.AddMinutes(-5)), (key.Id, Get, 200, Now.AddDays(-1)));
        await ScanAsync(key.Id, ScanStatus.Done, 2, Tokens(100, 20), Now.AddHours(-1));
        await ScanAsync(key.Id, ScanStatus.Processing, 3, null, Now.AddHours(-2));

        var json = await UsageAsync();

        Assert.Equal(("today", "hour"), (json.Text("range"), json.Text("bucket")));
        var totals = json.GetProperty("totals");
        Assert.Equal((3, 2, 120L), (totals.GetProperty("requests").GetInt32(), totals.GetProperty("submissions_processed").GetInt32(),
            totals.GetProperty("ai_tokens").GetInt64()));
        var endpoints = json.GetProperty("endpoints").EnumerateArray()
            .ToDictionary(e => e.Text("endpoint"), e => (e.GetProperty("requests").GetInt32(), e.GetProperty("succeeded").GetInt32(), e.GetProperty("failed").GetInt32()));
        Assert.Equal((2, 2, 0), endpoints[Create]);
        Assert.Equal((1, 0, 1), endpoints[Get]);
        Assert.Equal(3, Sum(json.GetProperty("series"), "by_key"));
        Assert.Equal(3, Sum(json.GetProperty("series"), "by_endpoint"));
    }

    [Fact]
    public async Task ScanWithoutAiUsage_CountsZeroTokens()
    {
        await ScanAsync(null, ScanStatus.Done, 1, null, Now.AddHours(-1));
        await ScanAsync(null, ScanStatus.Done, 1, "{}", Now.AddHours(-1));

        var totals = (await UsageAsync()).GetProperty("totals");
        Assert.Equal((0L, 2), (totals.GetProperty("ai_tokens").GetInt64(), totals.GetProperty("submissions_processed").GetInt32()));
    }

    [Fact]
    public async Task Buckets_UseVietnamTime()
    {
        await RequestsAsync((null, Get, 200, new DateTimeOffset(2026, 12, 23, 23, 30, 0, TimeSpan.Zero)),   // 06:30 VN ngày 24
            (null, Get, 200, new DateTimeOffset(2026, 12, 23, 16, 30, 0, TimeSpan.Zero)));                // 23:30 VN ngày 23

        var json = await UsageAsync("?range=today");

        var series = json.GetProperty("series").EnumerateArray().ToList();
        Assert.Equal(24, series.Count);
        Assert.Equal("2026-12-24T00:00:00+07:00", series[0].Text("start"));
        Assert.Equal("2026-12-24T06:00:00+07:00", series[6].Text("start"));
        Assert.Equal(1, series[6].GetProperty("by_key").GetProperty("legacy").GetInt32());
        Assert.Equal(1, json.GetProperty("totals").GetProperty("requests").GetInt32());
    }

    [Fact]
    public async Task Buckets_HaveAiTokensPerKey()
    {
        var (_, key) = await Db.SeedKeyAsync("may-chu", Me);
        await ScanAsync(key.Id, ScanStatus.Done, 1, Tokens(100, 20), Now.AddHours(-1));   // 11:00 VN
        await ScanAsync(key.Id, ScanStatus.Done, 1, Tokens(5, 0), Now.AddHours(-1));
        await ScanAsync(null, ScanStatus.Done, 1, Tokens(7, 0), Now.AddHours(-1));
        await ScanAsync(null, ScanStatus.Processing, 1, null, Now.AddHours(-2));

        var series = (await UsageAsync()).GetProperty("series").EnumerateArray().ToList();

        var at11 = series[11].GetProperty("tokens_by_key");
        Assert.Equal((125L, 7L), (at11.GetProperty(key.Id.ToString()).GetInt64(), at11.GetProperty("legacy").GetInt64()));
        Assert.Empty(series[10].GetProperty("tokens_by_key").EnumerateObject());
    }

    [Fact]
    public async Task SevenDays_HasDailyBuckets()
    {
        await RequestsAsync((null, Get, 200, new DateTimeOffset(2026, 12, 17, 18, 0, 0, TimeSpan.Zero)),  // 01:00 VN ngày 18
            (null, Get, 200, new DateTimeOffset(2026, 12, 17, 16, 0, 0, TimeSpan.Zero)));                // 23:00 VN ngày 17: ngoài khoảng

        var json = await UsageAsync("?range=7d");

        Assert.Equal("day", json.Text("bucket"));
        var series = json.GetProperty("series").EnumerateArray().ToList();
        Assert.Equal(7, series.Count);
        Assert.Equal("2026-12-18T00:00:00+07:00", series[0].Text("start"));
        Assert.Equal(1, series[0].GetProperty("by_key").GetProperty("legacy").GetInt32());
        Assert.Equal(30, (await UsageAsync("?range=30d")).GetProperty("series").GetArrayLength());
    }

    [Fact]
    public async Task FiltersByKey()
    {
        var (_, a) = await Db.SeedKeyAsync("a", Me);
        var (_, b) = await Db.SeedKeyAsync("b", Me);
        await RequestsAsync((a.Id, Get, 200, Now.AddHours(-1)), (b.Id, Get, 200, Now.AddHours(-1)), (null, Get, 200, Now.AddHours(-1)));
        await ScanAsync(a.Id, ScanStatus.Done, 1, Tokens(10, 0), Now.AddHours(-1));
        await ScanAsync(null, ScanStatus.Done, 1, Tokens(5, 0), Now.AddHours(-1));

        int Requests(JsonElement j) => j.GetProperty("totals").GetProperty("requests").GetInt32();
        var byA = await UsageAsync($"?key_id={a.Id}");
        Assert.Equal(1, Requests(byA));
        Assert.Equal(10L, byA.GetProperty("totals").GetProperty("ai_tokens").GetInt64());
        Assert.Equal(1, Requests(await UsageAsync("?key_id=legacy")));
        Assert.Equal(3, Requests(await UsageAsync()));
    }

    [Fact]
    public async Task RevokedKey_StillShownInKeys()
    {
        var (_, revoked) = await Db.SeedKeyAsync("cu", Me, revokedAt: Now.AddHours(-3));
        await RequestsAsync((revoked.Id, Get, 200, Now.AddHours(-4)), (null, Get, 200, Now.AddHours(-1)));

        var keys = (await UsageAsync()).GetProperty("keys").EnumerateArray()
            .ToDictionary(k => k.Text("id"), k => (k.Text("name"), k.GetProperty("revoked").GetBoolean()));
        Assert.Equal(("cu", true), keys[revoked.Id.ToString()]);
        Assert.Equal(("Khóa cũ (cấu hình)", false), keys["legacy"]);
    }

    // Mỗi người một khóa, thêm một khóa không chủ và một lượt gọi bằng khóa cấu hình; mỗi khóa dùng số token khác nhau
    private async Task<(User Developer, Guid Own, Guid Others, Guid Ownerless)> SeedOwnersAsync()
    {
        var developer = Db.SeedUser();
        var (_, own) = await Db.SeedKeyAsync("cua-toi", developer);
        var (_, others) = await Db.SeedKeyAsync("cua-admin", Me);
        var (_, ownerless) = await Db.SeedKeyAsync("khong-chu");
        var rows = new (Guid? Key, int Tokens)[] { (own.Id, 1), (others.Id, 10), (ownerless.Id, 100), (null, 1000) };
        foreach (var (key, tokens) in rows)
        {
            await RequestsAsync((key, Get, 200, Now.AddHours(-1)));
            await ScanAsync(key, ScanStatus.Done, 1, Tokens(tokens, 0), Now.AddHours(-1));
        }
        return (developer, own.Id, others.Id, ownerless.Id);
    }

    private static (int, long) RequestsAndTokens(JsonElement usage) => (usage.GetProperty("totals").GetProperty("requests").GetInt32(),
        usage.GetProperty("totals").GetProperty("ai_tokens").GetInt64());

    [Fact]
    public async Task Developer_SeesOnlyOwnKeys()
    {
        var (developer, own, others, _) = await SeedOwnersAsync();

        var usage = await UsageAsync(viewer: developer);
        Assert.Equal((1, 1L), RequestsAndTokens(usage));
        Assert.Equal([own.ToString()], usage.GetProperty("keys").EnumerateArray().Select(k => k.Text("id")));
        Assert.Equal((0, 0L), RequestsAndTokens(await UsageAsync($"?key_id={others}", developer)));
        Assert.Equal((0, 0L), RequestsAndTokens(await UsageAsync("?key_id=legacy", developer)));

        var log = await (await Client(developer).GetAsync("/api/v1/portal/requests")).JsonOf();
        Assert.Equal(["cua-toi"], log.GetProperty("items").EnumerateArray().Select(i => i.Text("key_name")));
    }

    [Fact]
    public async Task Admin_AlsoSeesCallsWithoutOwner_ButNotOtherAccounts()
    {
        var (_, own, _, _) = await SeedOwnersAsync();

        // Me là admin: khóa của mình (10) + khóa không chủ (100) + khóa cấu hình (1000)
        Assert.Equal((3, 1110L), RequestsAndTokens(await UsageAsync()));
        Assert.Equal((0, 0L), RequestsAndTokens(await UsageAsync($"?key_id={own}")));
        var log = await LogAsync();
        Assert.Equal(["Khóa cũ (cấu hình)", "cua-admin", "khong-chu"],
            log.GetProperty("items").EnumerateArray().Select(i => i.Text("key_name")).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task UnknownRange_IsBadRequest()
    {
        await (await Client().GetAsync("/api/v1/portal/usage?range=1y")).AssertError(HttpStatusCode.BadRequest, "bad_request");
    }

    private async Task<JsonElement> LogAsync(string query = "") =>
        await (await Client().GetAsync($"/api/v1/portal/requests{query}")).JsonOf();

    private static List<int> Statuses(JsonElement log) =>
        log.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("status_code").GetInt32()).ToList();

    [Fact]
    public async Task Requests_NewestFirst_FilteredByRangeKeyAndErrors()
    {
        var (_, key) = await Db.SeedKeyAsync("may-chu", Me);
        await RequestsAsync((key.Id, Get, 500, Now.AddDays(-1)));
        await RequestsAsync((key.Id, Create, 202, Now.AddHours(-3)));
        await RequestsAsync((key.Id, Get, 404, Now.AddHours(-2)));
        await RequestsAsync((null, Get, 200, Now.AddHours(-1)));

        var log = await LogAsync();

        Assert.Equal([200, 404, 202], Statuses(log));
        var items = log.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(("Khóa cũ (cấu hình)", "may-chu"), (items[0].Text("key_name"), items[1].Text("key_name")));
        Assert.Equal(Get, items[1].Text("endpoint"));
        Assert.Equal(Now.AddHours(-2), items[1].GetProperty("created_at").GetDateTimeOffset());
        Assert.Equal(JsonValueKind.Null, log.GetProperty("next").ValueKind);
        Assert.Equal([404], Statuses(await LogAsync("?errors_only=true")));
        Assert.Equal([404, 202], Statuses(await LogAsync($"?key_id={key.Id}")));
        Assert.Equal([200], Statuses(await LogAsync("?key_id=legacy")));
        Assert.Equal([200, 404, 202, 500], Statuses(await LogAsync("?range=7d")));
    }

    [Fact]
    public async Task Requests_PagesWithoutGapsOrRepeats()
    {
        await RequestsAsync([.. Enumerable.Range(0, 25).Select(i => ((Guid?)null, Get, 200, Now.AddMinutes(i - 60)))]);

        var first = await LogAsync();
        var second = await LogAsync($"?before={first.GetProperty("next").GetInt64()}");

        static IEnumerable<long> Ids(JsonElement log) => log.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt64());
        Assert.Equal((20, 5), (Ids(first).Count(), Ids(second).Count()));
        Assert.Equal(25, Ids(first).Concat(Ids(second)).Distinct().Count());
        Assert.Equal(JsonValueKind.Null, second.GetProperty("next").ValueKind);
    }

    [Fact]
    public async Task Requests_ShowAiTokensOfTheScanTheyCreated()
    {
        async Task CallAsync(ScanStatus? status, string? config)
        {
            Scan? scan = status == null ? null : Data.Scan(status.Value);
            if (scan != null) { scan.PipelineConfig = config; await Db.SaveAsync(scan); }
            await using var ctx = Db.Context();
            ctx.ApiRequests.Add(new ApiRequest { Method = "POST", Endpoint = Create, StatusCode = 202, ScanId = scan?.Id, CreatedAt = Now.AddHours(-1) });
            await ctx.SaveChangesAsync();
        }
        await CallAsync(ScanStatus.Done, Tokens(100, 20));
        await CallAsync(ScanStatus.Processing, null);     // chưa xong: chưa biết
        await CallAsync(ScanStatus.Done, Tokens(0, 0));   // xong, không cần gọi AI
        await CallAsync(null, null);                      // không tạo lượt quét

        var tokens = (await LogAsync()).GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("ai_tokens") is { ValueKind: JsonValueKind.Number } n ? n.GetInt64() : (long?)null).ToList();

        Assert.Equal([null, 0L, null, 120L], tokens);
    }

    private const string CsvHeader = "Thời điểm (GMT+7),Tên khóa,Endpoint,Mã trả về,Token AI";

    /// <summary>Các dòng dữ liệu của tệp xuất ra, sau khi kiểm tra BOM và dòng tiêu đề.</summary>
    private async Task<string[]> ExportAsync(string query = "", User? viewer = null)
    {
        var response = await Client(viewer).GetAsync($"/api/v1/portal/requests/export{query}");
        Assert.Equal((HttpStatusCode.OK, "text/csv"), (response.StatusCode, response.Content.Headers.ContentType?.MediaType));
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal(Encoding.UTF8.GetPreamble(), bytes[..3]);
        var lines = Encoding.UTF8.GetString(bytes[3..]).Split("\r\n");
        Assert.Equal((CsvHeader, ""), (lines[0], lines[^1]));
        return lines[1..^1];
    }

    [Fact]
    public async Task Export_FollowsFilters_AndShowsVietnamTimeAndTokens()
    {
        var (_, key) = await Db.SeedKeyAsync("may-chu", Me);
        var scan = Data.Scan(ScanStatus.Done);
        scan.PipelineConfig = Tokens(100, 20);
        await Db.SaveAsync(scan);
        await RequestsAsync((key.Id, Get, 500, Now.AddDays(-1)));
        await using (var ctx = Db.Context())
        {
            ctx.ApiRequests.Add(new ApiRequest { ApiKeyId = key.Id, Method = "POST", Endpoint = Create, StatusCode = 202, ScanId = scan.Id, CreatedAt = Now.AddHours(-3) });
            await ctx.SaveChangesAsync();
        }
        await RequestsAsync((key.Id, Get, 404, Now.AddHours(-2)));
        await RequestsAsync((null, Get, 200, Now.AddHours(-1)));

        var yesterday = $"2026-12-23 12:00:00,may-chu,{Get},500,";
        var created = $"2026-12-24 09:00:00,may-chu,{Create},202,120";
        var missing = $"2026-12-24 10:00:00,may-chu,{Get},404,";
        var legacy = $"2026-12-24 11:00:00,Khóa cũ (cấu hình),{Get},200,";
        Assert.Equal([legacy, missing, created], await ExportAsync());
        Assert.Equal([legacy, missing, created, yesterday], await ExportAsync("?range=7d"));
        Assert.Equal([missing, created], await ExportAsync($"?key_id={key.Id}"));
        Assert.Equal([missing, yesterday], await ExportAsync($"?range=30d&key_id={key.Id}&errors_only=true"));
    }

    [Fact]
    public async Task Export_HasEveryRow_NotJustOnePage()
    {
        await RequestsAsync([.. Enumerable.Range(0, 65).Select(i => ((Guid?)null, Get, 200, Now.AddMinutes(i - 100)))]);

        Assert.Equal(65, (await ExportAsync()).Distinct().Count());
    }

    [Fact]
    public async Task Export_ShowsOnlyOwnKeys()
    {
        var (developer, own, others, _) = await SeedOwnersAsync();

        Assert.Contains(",cua-toi,", Assert.Single(await ExportAsync(viewer: developer)));
        Assert.Empty(await ExportAsync($"?key_id={others}", developer));
        Assert.Empty(await ExportAsync("?key_id=legacy", developer));
        // Admin như ở nhật ký: thêm được lượt gọi không có chủ, không thấy khóa của tài khoản khác
        Assert.Equal(3, (await ExportAsync()).Length);
        Assert.Empty(await ExportAsync($"?key_id={own}"));
    }

    [Theory]
    [InlineData("=HYPERLINK(\"http://x\"),1", "\"'=HYPERLINK(\"\"http://x\"\"),1\"")]
    [InlineData("+1", "'+1")]
    [InlineData("-1", "'-1")]
    [InlineData("@sum", "'@sum")]
    [InlineData("a, \"b\"", "\"a, \"\"b\"\"\"")]
    [InlineData("Máy chủ = 1", "Máy chủ = 1")]
    public async Task Export_EscapesKeyNames(string name, string cell)
    {
        var (_, key) = await Db.SeedKeyAsync(name, Me);
        await RequestsAsync((key.Id, Get, 200, Now.AddHours(-1)));

        Assert.Equal([$"2026-12-24 11:00:00,{cell},{Get},200,"], await ExportAsync());
    }

    [Theory]
    [InlineData("?range=1y")]
    [InlineData("?key_id=abc")]
    public async Task Requests_BadFilter_IsBadRequest(string query)
    {
        await (await Client().GetAsync("/api/v1/portal/requests/export" + query)).AssertError(HttpStatusCode.BadRequest, "bad_request");
        await (await Client().GetAsync("/api/v1/portal/requests" + query)).AssertError(HttpStatusCode.BadRequest, "bad_request");
    }
}
