using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Tests;

/// <summary>S01: POST /scans.</summary>
public class CreateScanTests(PostgresFixture pg) : ApiTestBase(pg)
{
    [Theory]
    [InlineData("python", ScanLanguage.Python, 1, null, Data.Sum, 7)]
    [InlineData("CPP", ScanLanguage.Cpp, 3, "#include <vector>\n", Data.CppSum, 8)]
    [InlineData("cpp", ScanLanguage.Cpp, 2, null, "int a;", 1)] // không xuống dòng cuối
    public async Task Accepted_StoresScanAndQueuesIt(string language, ScanLanguage stored, int count, string? template, string code, int lines)
    {
        var factory = Factory();
        var submissions = Enumerable.Range(1, count).Select(i => ($"sub_{i}", code)).ToArray();

        var response = await factory.Client().PostAsJsonAsync($"{Data.Base}/scans", Data.ScanBody(language, template, submissions));

        var json = await response.JsonOf(HttpStatusCode.Accepted);
        Assert.Equal(["scan_id", "status"], json.Keys());
        Assert.Equal("processing", json.Text("status"));
        await using var ctx = Db.Context();
        var scan = await ctx.Scans.Include(s => s.Submissions).SingleAsync();
        Assert.Equal(json.Text("scan_id"), scan.PublicId);
        Assert.Equal((ScanSource.Api, stored, ScanStatus.Processing, template), (scan.Source, scan.Language, scan.Status, scan.TemplateCode));
        Assert.Equal(count, scan.Submissions.Count);
        Assert.All(scan.Submissions, s => Assert.Equal((code, lines, "SV-" + s.ExternalId), (s.SourceCode, s.LineCount, s.StudentId)));
        Assert.Equal([scan.Id], await factory.DrainQueueAsync());
    }

    [Fact]
    public async Task ContractExample_IsAccepted_AndResponseHasSameShape()
    {
        var examples = Path.Combine(RepoRoot(), "docs", "api", "examples");
        using var request = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(examples, "post-scan.request.json")));
        using var expected = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(examples, "post-scan.response.json")));

        var response = await Factory().Client().PostAsync($"{Data.Base}/scans",
            new StringContent(request.RootElement.GetProperty("body").GetRawText(), Encoding.UTF8, "application/json"));

        var json = await response.JsonOf((HttpStatusCode)expected.RootElement.GetProperty("http_status").GetInt32());
        Assert.Equal(expected.RootElement.GetProperty("body").Keys(), json.Keys());
    }

    internal static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (Directory.Exists(Path.Combine(dir.FullName, "docs", "api")))
                return dir.FullName;
        throw new DirectoryNotFoundException("Không tìm thấy thư mục gốc dự án.");
    }
}

/// <summary>S02: GET /scans/{id}.</summary>
public class GetScanTests(PostgresFixture pg) : ApiTestBase(pg)
{
    [Fact]
    public async Task MatchedLines_ExcludeTemplateAndBlankEdgesAfterProcessing()
    {
        var scan = Data.Scan();
        scan.TemplateCode = "def read_input():\r\n    return input().split()";
        foreach (var id in new[] { "a", "b" })
            scan.AddSubmission(id, $"{id} = 1  \r\n\r\n{scan.TemplateCode}\r\n\t\r\ny = 2 + 3\r\n");
        await Db.SaveAsync(scan);
        await using var worker = new WorkerHarness(Db);
        await worker.StartAsync();
        await worker.WaitForAsync(scan.Id, ScanStatus.Done);

        var json = await (await Factory().Client().GetAsync($"{Data.Base}/scans/{scan.PublicId}")).JsonOf();
        var results = json.GetProperty("results").EnumerateArray().ToArray();
        Assert.Equal(2, results.Length);
        foreach (var result in results)
        {
            var lines = result.GetProperty("matched_lines").EnumerateArray()
                .Select(r => (r.GetProperty("from_line").GetInt32(), r.GetProperty("to_line").GetInt32()));
            Assert.Equal([(1, 1), (6, 6)], lines);
        }
    }

    [Theory]
    [InlineData(ScanStatus.Queued, "processing")]
    [InlineData(ScanStatus.Processing, "processing")]
    [InlineData(ScanStatus.Failed, "failed")]
    public async Task UnfinishedScan_HasStatusOnly(ScanStatus stored, string expected)
    {
        var scan = Data.Scan(stored);
        scan.AddSubmission("a");
        await Db.SaveAsync(scan);

        var json = await (await Factory().Client().GetAsync($"{Data.Base}/scans/{scan.PublicId}")).JsonOf();

        Assert.Equal(["scan_id", "status"], json.Keys());
        Assert.Equal(expected, json.Text("status"));
    }

    [Theory]
    [InlineData(null, "https://example.com/reports")]
    [InlineData("https://bao-cao.test/r", "https://bao-cao.test/r")]
    public async Task DoneScan_EachSubmissionOnce_WithBestMatch(string? configuredBase, string expectedBase)
    {
        var scan = Data.Scan(ScanStatus.Done);
        var a = scan.AddSubmission("A");
        var b = scan.AddSubmission("B");
        var c = scan.AddSubmission("C");
        scan.AddSubmission("D");
        // Đoạn của mỗi bài khác nhau để phát hiện lấy nhầm phía; end_column 0 nghĩa là kết thúc ở dòng trước
        static string Segments(PairSide a, PairSide b) => JsonSerializer.Serialize(new
        {
            a = new[] { new { start_line = a.Start, start_column = 0, end_line = a.End, end_column = a.EndColumn } },
            b = new[] { new { start_line = b.Start, start_column = 0, end_line = b.End, end_column = b.EndColumn } },
        });
        var swapAb = string.CompareOrdinal(a.Id.ToString(), b.Id.ToString()) > 0;
        PairSide sideA = new(1, 3, 0), sideB = new(4, 6, 5);
        scan.AddPair(a, b, 80, RiskLevel.High, "giải thích AB",
            swapAb ? Segments(sideB, sideA) : Segments(sideA, sideB));
        scan.AddPair(a, c, 40, RiskLevel.Low, "giải thích AC", """{"a":[],"b":[]}""");
        await Db.SaveAsync(scan);

        var factory = Factory(reportBaseUrl: configuredBase);
        var json = await (await factory.Client().GetAsync($"{Data.Base}/scans/{scan.PublicId}")).JsonOf();

        Assert.Equal("done", json.Text("status"));
        var results = json.GetProperty("results").EnumerateArray().ToDictionary(r => r.Text("submission_id"));
        Assert.Equal(["A", "B", "C", "D"], results.Keys.Order());

        Assert.Equal((80, "B", "high", "giải thích AB"), Summary(results["A"]));
        Assert.Equal((80, "A", "high", "giải thích AB"), Summary(results["B"]));
        Assert.Equal((40, "A", "low", "giải thích AC"), Summary(results["C"]));
        Assert.Equal((1, 2), Lines(results["A"]));
        Assert.Equal((4, 6), Lines(results["B"]));

        var d = results["D"];
        Assert.Equal(0, d.GetProperty("max_similarity").GetDouble());
        Assert.Equal(JsonValueKind.Null, d.GetProperty("matched_with_submission_id").ValueKind);
        Assert.Empty(d.GetProperty("matched_lines").EnumerateArray());
        Assert.Equal("low", d.Text("risk_level"));
        Assert.All(results.Values, r => Assert.Equal($"{expectedBase}/{scan.PublicId}/{r.Text("submission_id")}", r.Text("report_url")));
        Assert.Equal("SV-A", results["A"].Text("student_id"));

        // Đúng tên trường và kiểu như mẫu hợp đồng
        using var example = JsonDocument.Parse(await File.ReadAllTextAsync(
            Path.Combine(CreateScanTests.RepoRoot(), "docs", "api", "examples", "get-scan.response-done.json")));
        var sample = example.RootElement.GetProperty("body").GetProperty("results")[0];
        Assert.Equal(sample.Keys(), results["A"].Keys());
        Assert.All(sample.EnumerateObject(), p => Assert.Equal(p.Value.ValueKind, results["A"].GetProperty(p.Name).ValueKind));
    }

    // Mã bài do Nhóm 1.2 đặt, có thể chứa ký tự mang nghĩa riêng trong địa chỉ web
    [Theory]
    [InlineData("SV01/bai 1#2?x=50%", "SV01%2Fbai%201%232%3Fx%3D50%25")]
    [InlineData("Bài_1-A.py~", "B%C3%A0i_1-A.py~")]
    [InlineData("sub_001", "sub_001")]
    public async Task ReportUrl_EncodesSubmissionId(string id, string encoded)
    {
        var scan = Data.Scan(ScanStatus.Done);
        scan.AddPair(scan.AddSubmission(id), scan.AddSubmission("B"), 50);
        await Db.SaveAsync(scan);

        var json = await (await Factory(reportBaseUrl: "https://web.test/reports").Client().GetAsync($"{Data.Base}/scans/{scan.PublicId}")).JsonOf();

        var result = json.GetProperty("results").EnumerateArray().Single(r => r.Text("submission_id") == id);
        Assert.Equal($"https://web.test/reports/{scan.PublicId}/{encoded}", result.Text("report_url"));
    }

    // docker-compose truyền chuỗi rỗng khi .env chưa điền REPORT_BASE_URL
    [Theory]
    [InlineData("https://env.test/reports", "https://env.test/reports")]
    [InlineData("", "https://file.test/reports")]
    public async Task ReportBaseUrl_FromEnvironment_BeatsConfigFile_UnlessEmpty(string fromEnvironment, string expectedBase)
    {
        var scan = Data.Scan(ScanStatus.Done);
        scan.AddSubmission("A");
        await Db.SaveAsync(scan);
        var factory = Factory(reportBaseUrl: "https://file.test/reports")
            .WithWebHostBuilder(b => b.UseSetting("ReportBaseUrl", fromEnvironment));
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-API-Key", ApiFactory.Key);

        var json = await (await client.GetAsync($"{Data.Base}/scans/{scan.PublicId}")).JsonOf();

        Assert.Equal($"{expectedBase}/{scan.PublicId}/A", Assert.Single(json.GetProperty("results").EnumerateArray()).Text("report_url"));
    }

    private record PairSide(int Start, int End, int EndColumn);

    private static (double, string, string, string) Summary(JsonElement r) => (r.GetProperty("max_similarity").GetDouble(),
        r.Text("matched_with_submission_id"), r.Text("risk_level"), r.Text("ai_explanation"));

    private static (int, int) Lines(JsonElement r)
    {
        var line = Assert.Single(r.GetProperty("matched_lines").EnumerateArray());
        return (line.GetProperty("from_line").GetInt32(), line.GetProperty("to_line").GetInt32());
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("""[{"start_line":1}]""")]
    [InlineData("""{}""")]
    public async Task OldSegmentFormat_GivesEmptyLines(string segments)
    {
        var scan = Data.Scan(ScanStatus.Done);
        scan.AddPair(scan.AddSubmission("A"), scan.AddSubmission("B"), 50, segments: segments);
        await Db.SaveAsync(scan);

        var json = await (await Factory().Client().GetAsync($"{Data.Base}/scans/{scan.PublicId}")).JsonOf();

        Assert.All(json.GetProperty("results").EnumerateArray(), r =>
        {
            Assert.Empty(r.GetProperty("matched_lines").EnumerateArray());
            Assert.Equal("low", r.Text("risk_level"));
            Assert.Equal("", r.Text("ai_explanation"));
        });
    }

    [Fact]
    public async Task UnknownId_AndUploadScan_Return404()
    {
        var upload = Data.Scan(ScanStatus.Done, ScanSource.Upload);
        await Db.SaveAsync(upload);
        var client = Factory().Client();

        await (await client.GetAsync($"{Data.Base}/scans/scan_khong_co")).AssertError(HttpStatusCode.NotFound, "not_found");
        await (await client.GetAsync($"{Data.Base}/scans/{upload.PublicId}")).AssertError(HttpStatusCode.NotFound, "not_found");
    }
}

/// <summary>S04: dòng trùng do AI chỉ ra và việc mở lượt quét của Nhóm 1.2 trên web giảng viên.</summary>
public class AiLinesTests(PostgresFixture pg) : ApiTestBase(pg)
{
    // Mỗi bài một khoảng dòng riêng, để phát hiện lấy nhầm bài
    private static LineRange AiLine(string name) => name == "a" ? new(2, 3) : new(5, 6);

    private static (int, int)[] Ranges(JsonElement lines) => lines.EnumerateArray()
        .Select(r => (r.GetProperty("from_line").GetInt32(), r.GetProperty("to_line").GetInt32())).ToArray();

    // DB xếp hai bài theo id, nên thử cả hai chiều
    private async Task<Scan> RunAsync(bool swapped, bool success = true)
    {
        Guid low = Guid.Parse("00000000-0000-0000-0000-000000000001"), high = Guid.Parse("f0000000-0000-0000-0000-000000000001");
        var scan = Data.Scan();
        scan.AddSubmission("a", Data.Sum, swapped ? high : low);
        scan.AddSubmission("b", Data.SumPlus, swapped ? low : high);
        await Db.SaveAsync(scan);
        var checker = new StubChecker((r, _) =>
        {
            LineRange la = AiLine(r.NameA), lb = AiLine(r.NameB);
            var raw = JsonSerializer.Serialize(new
            {
                risk_level = "high",
                matched_lines = new[] { new { from_line = la.FromLine, to_line = la.ToLine } },
                matched_lines_b = new[] { new { from_line = lb.FromLine, to_line = lb.ToLine } },
                ai_explanation = "AI nói",
            });
            return Task.FromResult(new PairCheckResult(success, "high", [la], [lb], "AI nói", "v4", 1,
                AttemptLogs: [new AiAttemptLog(1, "v4", [], raw, null, 1, 1, 1)], SimilarityPercent: 77));
        });
        await using var worker = new WorkerHarness(Db, checker, WorkerData.SelectAll);
        await worker.StartAsync();
        await worker.WaitForAsync(scan.Id, ScanStatus.Done);
        return scan;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetScan_ReturnsAiLines_OfTheRightSubmission(bool swapped)
    {
        var scan = await RunAsync(swapped);

        var json = await (await Factory().Client().GetAsync($"{Data.Base}/scans/{scan.PublicId}")).JsonOf();

        var results = json.GetProperty("results").EnumerateArray().ToDictionary(r => r.Text("submission_id"));
        Assert.Equal([(2, 3)], Ranges(results["a"].GetProperty("matched_lines")));
        Assert.Equal([(5, 6)], Ranges(results["b"].GetProperty("matched_lines")));
    }

    [Fact]
    public async Task AiFailure_KeepsLayer1Lines()
    {
        var scan = await RunAsync(swapped: false, success: false);

        var json = await (await Factory().Client().GetAsync($"{Data.Base}/scans/{scan.PublicId}")).JsonOf();

        Assert.All(json.GetProperty("results").EnumerateArray(), r =>
        {
            var lines = Ranges(r.GetProperty("matched_lines"));
            Assert.NotEmpty(lines);
            Assert.DoesNotContain((AiLine(r.Text("submission_id")).FromLine, AiLine(r.Text("submission_id")).ToLine), lines);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FullReport_OpensApiScan_AndRawAiAnswerMatchesPairOrder(bool swapped)
    {
        var scan = await RunAsync(swapped);

        var json = await (await Factory().Client().GetAsync($"{Data.Base}/analyze/{scan.PublicId}?min_similarity=0")).JsonOf();

        var pair = Assert.Single(json.GetProperty("pairs").EnumerateArray());
        Assert.Equal(77, pair.GetProperty("ai_score").GetInt32());
        using var raw = JsonDocument.Parse(pair.Text("ai_explanation"));
        LineRange a = AiLine(pair.Text("submission_a")), b = AiLine(pair.Text("submission_b"));
        Assert.Equal([(a.FromLine, a.ToLine)], Ranges(raw.RootElement.GetProperty("matched_lines")));
        Assert.Equal([(b.FromLine, b.ToLine)], Ranges(raw.RootElement.GetProperty("matched_lines_b")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Compare_ReturnsAiLines_InRequestedOrder(bool swapped)
    {
        var scan = await RunAsync(swapped);

        var json = await (await Factory().Client().GetAsync($"{Data.Base}/analyze/{scan.PublicId}/compare?a=a&b=b")).JsonOf();

        Assert.Equal([(2, 3)], Ranges(json.GetProperty("a").GetProperty("ai_lines")));
        Assert.Equal([(5, 6)], Ranges(json.GetProperty("b").GetProperty("ai_lines")));
    }
}

/// <summary>S03: dữ liệu sai.</summary>
public class InvalidScanRequestTests(PostgresFixture pg) : ApiTestBase(pg)
{
    private const string Sub = """{"submission_id":"s1","student_id":"SV1","source_code":"x = 1"}""";

    private static string Body(string submissions = $"[{Sub}]", string language = "\"python\"", string assignment = "\"BT01\"") =>
        $$"""{"assignment_id":{{assignment}},"language":{{language}},"submissions":{{submissions}}}""";

    public static TheoryData<string> Invalid => new()
    {
        "{",
        "",
        "null",
        $$"""{"language":"python","submissions":[{{Sub}}]}""",
        Body(assignment: "\"  \""),
        Body(submissions: "[]"),
        Body(submissions: "null"),
        Body(submissions: "[null]"),
        Body(submissions: $"[{Sub},{Sub}]"),
        Body(submissions: """[{"student_id":"SV1","source_code":"x"}]"""),
        Body(submissions: """[{"submission_id":"s1","source_code":"x"}]"""),
        Body(submissions: """[{"submission_id":"s1","student_id":"SV1"}]"""),
        Body(submissions: """[{"submission_id":"s1","student_id":"SV1","source_code":"   "}]"""),
        Body(language: "\"java\""),
        Body(language: "\"1\""),
        Body(language: "1"),
        Body(language: "null"),
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public async Task BadData_Returns400_AndStoresNothing(string body)
    {
        var factory = Factory();

        var response = await factory.Client().PostAsync($"{Data.Base}/scans", new StringContent(body, Encoding.UTF8, "application/json"));

        await response.AssertError(HttpStatusCode.BadRequest, "bad_request");
        await AssertNothingStored(factory);
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/xml")]
    public async Task WrongContentType_Returns415(string contentType)
    {
        var factory = Factory();

        var response = await factory.Client().PostAsync($"{Data.Base}/scans", new StringContent(Body(), Encoding.UTF8, contentType));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        await AssertNothingStored(factory);
    }

    [Theory]
    [InlineData(-1024, HttpStatusCode.Accepted)]
    [InlineData(1, HttpStatusCode.RequestEntityTooLarge)]
    public async Task RequestSizeLimit20MiB_OnRealServer(int delta, HttpStatusCode expected)
    {
        var factory = KestrelFactory();
        var empty = Body("""[{"submission_id":"s1","student_id":"SV1","source_code":""}]""");
        var padding = new string('x', 20 * 1024 * 1024 + delta - empty.Length);
        var body = empty.Replace("\"source_code\":\"\"", $"\"source_code\":\"{padding}\"");

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Data.Base}/scans")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        request.Headers.ExpectContinue = true; // server từ chối trước khi client đẩy hết body
        var response = await factory.Client().SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
        await using var ctx = Db.Context();
        Assert.Equal(expected == HttpStatusCode.Accepted ? 1 : 0, await ctx.Scans.CountAsync());
    }

    private async Task AssertNothingStored(ApiFactory factory)
    {
        await using var ctx = Db.Context();
        Assert.Equal(0, await ctx.Scans.CountAsync());
        Assert.Empty(await factory.DrainQueueAsync());
    }
}
