using System.Net;
using System.Text;
using System.Text.Json;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CodeSimilarity.Api.Tests;

/// <summary>Z01, Z02: đọc ZIP.</summary>
public class ZipReaderTests
{
    private static (ZipContent? Content, string? Error) Read(byte[] zip) => ZipReader.Read(new MemoryStream(zip));

    [Fact]
    public void NestedFolders_PicksShallowestTemplate_SkipsHiddenAndEmpty_SortsOrdinal()
    {
        var (zip, error) = Read(Data.Zip(
            ("lop/sv_b/Main.PY", "b = 1"),
            ("lop/sv_a/main.py", "a = 1"),
            ("lop/Zed.py", "z = 1"),
            ("lop/sv_a/template.py", "deep"),
            ("lop/TEMPLATE.py", "shallow"),
            ("lop/.hidden.py", "x"),
            (".git/a.py", "x"),
            ("__MACOSX/lop/sv_a/main.py", "x"),
            ("lop/empty.py", ""),
            ("lop/readme.txt", "x")));

        Assert.Null(error);
        Assert.Equal(("python", "lop/TEMPLATE.py", "shallow"), (zip!.Language, zip.TemplateName, zip.TemplateCode));
        Assert.Equal(["lop/Zed.py", "lop/sv_a/main.py", "lop/sv_a/template.py", "lop/sv_b/Main.PY"],
            zip.Submissions.Select(s => s.Name));
        Assert.Equal("a = 1", zip.Submissions.Single(s => s.Name == "lop/sv_a/main.py").Code);
    }

    [Theory]
    [InlineData(".cpp")]
    [InlineData(".CC")]
    [InlineData(".cxx")]
    [InlineData(".h")]
    [InlineData(".Hpp")]
    public void CppExtensions_NoTemplate(string extension)
    {
        var (zip, _) = Read(Data.Zip(("a" + extension, "int a;")));

        Assert.Equal(("cpp", null, null), (zip!.Language, zip.TemplateName, zip.TemplateCode));
    }

    [Fact]
    public void Utf8Bom_IsRemoved_AndVietnameseKept()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("# tiếng Việt 😀")).ToArray();

        var (zip, _) = Read(Data.ZipBytes(("a.py", bytes)));

        Assert.Equal("# tiếng Việt 😀", zip!.Submissions.Single().Code);
    }

    public static TheoryData<byte[], string> Invalid => new()
    {
        { Encoding.UTF8.GetBytes("không phải zip"), "không phải zip" },
        { Data.Zip(("template.py", "x")), "ngoài template" },
        { Data.Zip(("readme.md", "x")), "không có file code" },
        { Data.Zip(), "không có file code" },
        { Data.Zip(("a.py", "x"), ("a.py", "y")), "trùng đường dẫn" },
        { Data.Zip(("a.py", "x"), ("b.cpp", "y")), "nhiều ngôn ngữ" },
        { Data.Zip(("template.cpp", "x"), ("b.py", "y")), "nhiều ngôn ngữ" },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void InvalidArchives(byte[] zip, string message)
    {
        var (content, error) = Read(zip);

        Assert.Null(content);
        Assert.Contains(message, error);
    }

    [Theory]
    [InlineData(299, true)]  // + template = 300
    [InlineData(300, false)] // + template = 301
    public void FileCountLimit_IncludesTemplate(int submissions, bool accepted)
    {
        var files = Enumerable.Range(0, submissions).Select(i => ($"s{i:000}.py", "x = 1")).Append(("template.py", "y"));

        var (zip, error) = Read(Data.Zip(files.ToArray()));

        Assert.Equal(accepted, zip != null);
        if (!accepted) Assert.Contains("quá 300", error);
    }

    [Theory]
    [InlineData(ZipReader.MaxEntryBytes, true)]
    [InlineData(ZipReader.MaxEntryBytes + 1, false)]
    public void EntrySizeLimit(int size, bool accepted)
    {
        var (zip, error) = Read(Data.ZipBytes(("a.py", Enumerable.Repeat((byte)'x', size).ToArray())));

        Assert.Equal(accepted, zip != null);
        if (!accepted) Assert.Contains("1 MB", error);
    }
}

public abstract class UploadTestBase(PostgresFixture pg) : ApiTestBase(pg)
{
    protected static byte[] ClassZip() => Data.Zip(
        ("a.py", Data.Sum), ("b.py", Data.SumRenamed), ("c.py", Data.SumPlus), ("d.py", Data.Unrelated), ("e.py", "# trống\n"));

    protected static async Task<JsonElement> UploadAsync(HttpClient client, byte[] zip, string? min = null) =>
        await (await client.PostAsync($"{Data.Base}/analyze", Data.Upload(zip, min))).JsonOf();

    protected static string[] PairNames(JsonElement response) => response.GetProperty("pairs").EnumerateArray()
        .Select(p => p.Text("submission_a") + "|" + p.Text("submission_b")).ToArray();
}

/// <summary>U01: POST /analyze.</summary>
public class UploadCreateTests(PostgresFixture pg) : UploadTestBase(pg)
{
    [Fact]
    public async Task DefaultMin30_SortedDescending_StoresEveryPairWithSharedCode()
    {
        var client = Factory().Client();

        var json = await UploadAsync(client, ClassZip());

        Assert.Equal(("done", "python", "BT01", 5, 30d), (json.Text("status"), json.Text("language"), json.Text("name"),
            json.GetProperty("submission_count").GetInt32(), json.GetProperty("min_similarity").GetDouble()));
        var scores = json.GetProperty("pairs").EnumerateArray().Select(p => p.GetProperty("similarity").GetDouble()).ToList();
        Assert.NotEmpty(scores);
        Assert.Equal(scores.OrderDescending(), scores);
        Assert.All(scores, s => Assert.True(s >= 30));

        await using var ctx = Db.Context();
        var scan = await ctx.Scans.Include(s => s.PairMatches).Include(s => s.Submissions).SingleAsync();
        Assert.Equal((ScanSource.Upload, ScanStatus.Done), (scan.Source, scan.Status));
        Assert.Equal(3, scan.PairMatches.Count); // a, b, c chung đoạn; d không chung gì
        Assert.Equal(["e.py"], scan.Submissions.Where(s => s.ParseFailed).Select(s => s.ExternalId));
    }

    [Fact]
    public async Task MinSimilarity_0_100_AndExactThreshold()
    {
        var client = Factory().Client();
        var all = await UploadAsync(client, ClassZip(), "0");
        var lowest = all.GetProperty("pairs").EnumerateArray().Min(p => p.GetProperty("similarity").GetDouble());
        Assert.InRange(lowest, 0.01, 99.99);

        var atThreshold = await UploadAsync(client, ClassZip(), lowest.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var above = await UploadAsync(client, ClassZip(), (lowest + 0.01).ToString(System.Globalization.CultureInfo.InvariantCulture));
        var full = await UploadAsync(client, ClassZip(), "100");

        Assert.Equal(3, PairNames(all).Length);
        Assert.Equal(3, PairNames(atThreshold).Length);
        Assert.True(PairNames(above).Length < 3);
        Assert.Equal(["a.py|b.py"], PairNames(full).Select(n => string.Join('|', n.Split('|').Order())));
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("100.01")]
    [InlineData("abc")]
    public async Task BadMinSimilarity_Returns400(string min)
    {
        var response = await Factory().Client().PostAsync($"{Data.Base}/analyze", Data.Upload(ClassZip(), min));

        await response.AssertError(HttpStatusCode.BadRequest, "bad_request");
    }

    [Fact]
    public async Task MissingFile_EmptyFile_AndInvalidZip_Return400_AndStoreNothing()
    {
        var client = Factory().Client();
        var noFile = new MultipartFormDataContent { { new StringContent("30"), "min_similarity" } };

        await (await client.PostAsync($"{Data.Base}/analyze", noFile)).AssertError(HttpStatusCode.BadRequest, "bad_request");
        await (await client.PostAsync($"{Data.Base}/analyze", Data.Upload([]))).AssertError(HttpStatusCode.BadRequest, "bad_request");
        await (await client.PostAsync($"{Data.Base}/analyze", Data.Upload([1, 2, 3]))).AssertError(HttpStatusCode.BadRequest, "bad_request");

        await using var ctx = Db.Context();
        Assert.Equal(0, await ctx.Scans.CountAsync());
    }

    [Fact]
    public async Task Cpp_EndToEnd_UploadThenGetThenCompare()
    {
        var client = Factory().Client();
        var created = await UploadAsync(client, Data.Zip(("x.cpp", Data.CppSum), ("y.cpp", "// sao\n" + Data.CppSum)));
        var id = created.Text("scan_id");

        var reopened = await (await client.GetAsync($"{Data.Base}/analyze/{id}")).JsonOf();
        var compare = await (await client.GetAsync($"{Data.Base}/analyze/{id}/compare?a=x.cpp&b=y.cpp")).JsonOf();

        Assert.Equal("cpp", reopened.Text("language"));
        Assert.Equal(PairNames(created), PairNames(reopened));
        Assert.Equal(100, compare.GetProperty("similarity").GetDouble());
        Assert.Equal(1, compare.GetProperty("a").GetProperty("segments")[0].GetProperty("start_line").GetInt32());
        Assert.Equal(2, compare.GetProperty("b").GetProperty("segments")[0].GetProperty("start_line").GetInt32());
        Assert.DoesNotContain("sao", compare.GetProperty("b").Text("code"));
    }
}

/// <summary>U02: mở lại và danh sách.</summary>
public class UploadReadTests(PostgresFixture pg) : UploadTestBase(pg)
{
    [Fact]
    public async Task ZipWithoutTemplate_WarnsAboutFileNameInZip_NotTemplateCode()
    {
        var created = await UploadAsync(Factory().Client(), ClassZip());

        var warning = Assert.Single(created.GetProperty("warnings").EnumerateArray()).GetString()!;
        Assert.StartsWith("Zip không có file template (đặt tên template.cpp hoặc template.py).", warning);
        Assert.DoesNotContain("template_code", warning);
    }

    [Fact]
    public async Task Reopen_WithLowerThreshold_ShowsFilteredPairs_GroupsWarningsSkipped()
    {
        var client = Factory().Client();
        var created = await UploadAsync(client, ClassZip(), "100");

        var reopened = await (await client.GetAsync($"{Data.Base}/analyze/{created.Text("scan_id")}?min_similarity=0")).JsonOf();

        Assert.Single(PairNames(created));
        Assert.Equal(3, PairNames(reopened).Length);
        var group = Assert.Single(reopened.GetProperty("identical_groups").EnumerateArray());
        Assert.Equal("renamedonly", group.Text("kind"));
        Assert.Equal("e.py", Assert.Single(reopened.GetProperty("skipped").EnumerateArray()).Text("submission"));
        Assert.Contains("template", Assert.Single(reopened.GetProperty("warnings").EnumerateArray()).GetString());
    }

    [Theory]
    [InlineData("", 1, 20, 20)]
    [InlineData("?page=0&page_size=0", 1, 1, 1)]
    [InlineData("?page=-5&page_size=101", 1, 100, 23)]
    [InlineData("?page=2&page_size=10", 2, 10, 10)]
    [InlineData("?page=9", 9, 20, 0)]
    public async Task List_OnlyUploads_NewestFirst_Paged(string query, int page, int size, int count)
    {
        var start = DateTimeOffset.UtcNow.AddDays(-1);
        var scans = Enumerable.Range(0, 23).Select(i =>
        {
            var scan = Data.Scan(ScanStatus.Done, ScanSource.Upload);
            scan.PublicId = $"scan_{i:00}";
            scan.CreatedAt = start.AddMinutes(i);
            return scan;
        }).ToList();
        scans[22].AddSubmission("a");
        var api = Data.Scan(ScanStatus.Done);
        var client = Factory().Client();
        var userId = await client.LoginAsync(Db);
        scans.ForEach(s => s.UserId = userId);
        // Lượt quét không đăng nhập và của người khác không được hiện trong lịch sử
        var anonymous = Data.Scan(ScanStatus.Done, ScanSource.Upload);
        var others = Data.Scan(ScanStatus.Done, ScanSource.Upload);
        others.UserId = await Factory().Client().LoginAsync(Db, "gv.khac@example.com");
        await Db.SaveAsync([.. scans, api, anonymous, others]);

        var json = await (await client.GetAsync($"{Data.Base}/analyze{query}")).JsonOf();

        Assert.Equal((page, size, 23), (json.GetProperty("page").GetInt32(), json.GetProperty("page_size").GetInt32(),
            json.GetProperty("total").GetInt32()));
        var ids = json.GetProperty("items").EnumerateArray().Select(i => i.Text("scan_id")).ToList();
        var expected = Enumerable.Range(0, 23).Reverse().Select(i => $"scan_{i:00}").Skip((page - 1) * size).Take(size).ToList();
        Assert.Equal(count, ids.Count);
        Assert.Equal(expected, ids);
        if (page == 1) Assert.Equal(1, json.GetProperty("items")[0].GetProperty("submission_count").GetInt32());
    }

    [Fact]
    public async Task List_WithoutLogin_Returns401() =>
        await (await Factory().Client().GetAsync($"{Data.Base}/analyze")).AssertError(HttpStatusCode.Unauthorized, "unauthorized");

    [Fact]
    public async Task OwnedScan_IsHiddenFromOthers()
    {
        var owner = Factory().Client();
        var scan = Data.Scan(ScanStatus.Done, ScanSource.Upload);
        scan.UserId = await owner.LoginAsync(Db);
        await Db.SaveAsync(scan);
        var url = $"{Data.Base}/analyze/{scan.PublicId}";

        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(url)).StatusCode);
        await (await Factory().Client().GetAsync(url)).AssertError(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task UnknownScan_Returns404_ButApiScanOpens()
    {
        var api = Data.Scan(ScanStatus.Done);
        await Db.SaveAsync(api);
        var client = Factory().Client();

        await (await client.GetAsync($"{Data.Base}/analyze/scan_khong_co")).AssertError(HttpStatusCode.NotFound, "not_found");
        // Nút "Xem báo cáo đầy đủ" trong báo cáo gửi Nhóm 1.2 mở chính lượt quét này
        Assert.Equal(api.PublicId, (await (await client.GetAsync($"{Data.Base}/analyze/{api.PublicId}")).JsonOf()).Text("scan_id"));
    }
}

/// <summary>U03: so sánh hai bài.</summary>
public class UploadCompareTests(PostgresFixture pg) : UploadTestBase(pg)
{
    [Fact]
    public async Task SwappingAandB_SwapsCodeContainmentAndSegments()
    {
        var client = Factory().Client();
        var id = (await UploadAsync(client, ClassZip(), "0")).Text("scan_id");
        var url = $"{Data.Base}/analyze/{id}/compare";

        var ac = await (await client.GetAsync($"{url}?a=a.py&b=c.py")).JsonOf();
        var ca = await (await client.GetAsync($"{url}?a=c.py&b=a.py")).JsonOf();

        Assert.Equal(("a.py", "c.py"), (ac.GetProperty("a").Text("name"), ac.GetProperty("b").Text("name")));
        Assert.Equal(("c.py", "a.py"), (ca.GetProperty("a").Text("name"), ca.GetProperty("b").Text("name")));
        Assert.Equal(ac.GetProperty("similarity").GetDouble(), ca.GetProperty("similarity").GetDouble());
        Assert.Equal(ac.GetProperty("a_in_b").GetDouble(), ca.GetProperty("b_in_a").GetDouble());
        Assert.Equal(ac.GetProperty("b_in_a").GetDouble(), ca.GetProperty("a_in_b").GetDouble());
        // a nằm trọn trong c (c dài hơn)
        Assert.Equal(100, ac.GetProperty("a_in_b").GetDouble());
        Assert.True(ac.GetProperty("b_in_a").GetDouble() < 100);
        Assert.Equal(ac.GetProperty("a").GetRawText(), ca.GetProperty("b").GetRawText());
        Assert.Equal(ac.GetProperty("b").GetRawText(), ca.GetProperty("a").GetRawText());
    }

    [Fact]
    public async Task StoredAiRegions_AreHiddenInDisplayedCode()
    {
        var scan = Data.Scan(ScanStatus.Done, ScanSource.Upload);
        scan.TemplateCode = "import heapq\n";
        scan.PipelineConfig = """{"k":8,"w":4,"ai_template_regions":{"a":[{"start_line":1,"start_column":0,"end_line":1,"end_column":18}]}}""";
        scan.AddPair(scan.AddSubmission("a"), scan.AddSubmission("b"), 50, segments: """{"a_in_b":1,"b_in_a":2,"a":[],"b":[]}""");
        await Db.SaveAsync(scan);

        var json = await (await Factory().Client().GetAsync($"{Data.Base}/analyze/{scan.PublicId}/compare?a=a&b=b")).JsonOf();

        Assert.DoesNotContain("def total", json.GetProperty("a").Text("code"));
        Assert.Contains("def total", json.GetProperty("b").Text("code"));
    }

    [Theory]
    [InlineData("khong_co", "a.py", "b.py", "scan_id")]
    [InlineData(null, "a.py", "zz.py", "bài nộp")]
    [InlineData(null, "a.py", "d.py", "điểm chung")]
    public async Task Missing_Returns404(string? scanId, string a, string b, string message)
    {
        var client = Factory().Client();
        var id = scanId ?? (await UploadAsync(client, ClassZip())).Text("scan_id");

        var response = await client.GetAsync($"{Data.Base}/analyze/{id}/compare?a={a}&b={b}");

        var json = await response.JsonOf(HttpStatusCode.NotFound);
        Assert.Contains(message, json.Text("message"));
    }
}

/// <summary>U04: dữ liệu cũ, lỗi pipeline, giới hạn request.</summary>
public class UploadRobustnessTests(PostgresFixture pg) : UploadTestBase(pg)
{
    [Theory]
    [InlineData(null)]
    [InlineData("[]")]
    [InlineData("{}")]
    public async Task OldConfigAndSegments_DoNotCause500(string? config)
    {
        var scan = Data.Scan(ScanStatus.Done, ScanSource.Upload);
        scan.PipelineConfig = config;
        scan.AddPair(scan.AddSubmission("a"), scan.AddSubmission("b"), 50); // segments "[]"
        await Db.SaveAsync(scan);
        var client = Factory().Client();

        var json = await (await client.GetAsync($"{Data.Base}/analyze/{scan.PublicId}")).JsonOf();
        var compare = await (await client.GetAsync($"{Data.Base}/analyze/{scan.PublicId}/compare?a=a&b=b")).JsonOf();

        foreach (var list in new[] { "identical_groups", "skipped", "warnings" })
            Assert.Empty(json.GetProperty(list).EnumerateArray());
        Assert.Empty(json.GetProperty("pairs")[0].GetProperty("segments_a").EnumerateArray());
        Assert.Empty(compare.GetProperty("a").GetProperty("segments").EnumerateArray());
    }

    private sealed class Broken : IOptions<CodeSimilarity.Api.Services.PairSelectionOptions>
    {
        public PairSelectionOptions Value => throw new InvalidOperationException("lỗi pipeline giả lập");
    }

    [Fact]
    public async Task PipelineError_StoresFailedScan_AndReturns500()
    {
        var factory = Factory(services: s => s.AddSingleton<IOptions<PairSelectionOptions>>(new Broken()));

        var response = await factory.Client().PostAsync($"{Data.Base}/analyze", Data.Upload(ClassZip()));

        await response.AssertError(HttpStatusCode.InternalServerError, "internal_error");
        await using var ctx = Db.Context();
        var scan = await ctx.Scans.SingleAsync();
        Assert.Equal((ScanStatus.Failed, "lỗi pipeline giả lập"), (scan.Status, scan.ErrorMessage));
        Assert.Equal(0, await ctx.Submissions.CountAsync());
    }

    [Fact]
    public async Task DuplicateEntryPaths_Return400()
    {
        var response = await Factory().Client().PostAsync($"{Data.Base}/analyze",
            Data.Upload(Data.Zip(("a.py", Data.Sum), ("a.py", Data.Sum))));

        await response.AssertError(HttpStatusCode.BadRequest, "bad_request");
    }

    [Theory]
    [InlineData(-1, HttpStatusCode.BadRequest)] // lọt giới hạn, bị từ chối vì không phải zip
    [InlineData(1, HttpStatusCode.RequestEntityTooLarge)]
    public async Task MultipartLimit_CountsWholeRequest(int delta, HttpStatusCode expected)
    {
        var factory = KestrelFactory();
        var overhead = (await Data.Upload([0]).ReadAsByteArrayAsync()).Length - 1;
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Data.Base}/analyze")
        {
            Content = Data.Upload(new byte[20 * 1024 * 1024 + delta - overhead]),
        };
        request.Headers.ExpectContinue = true;

        var response = await factory.Client().SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.RequestEntityTooLarge) await response.AssertError(expected, "payload_too_large");
    }
}
