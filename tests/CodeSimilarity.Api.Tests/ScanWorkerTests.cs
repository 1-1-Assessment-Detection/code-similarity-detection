using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CodeSimilarity.Api.Tests;

internal sealed class StubChecker(Func<PairCheckRequest, CancellationToken, Task<PairCheckResult>> check) : IPairChecker
{
    public ConcurrentQueue<PairCheckRequest> Requests { get; } = new();

    public Task<PairCheckResult> CheckAsync(PairCheckRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Enqueue(request);
        return check(request, cancellationToken);
    }

    public static StubChecker Returns(bool success, string risk = "high", string explanation = "AI nói") =>
        new((_, _) => Task.FromResult(new PairCheckResult(success, risk, [], [], explanation, "v2", 1)));
}

/// <summary>Scope factory cho phép cố tình làm hỏng scope thứ n.</summary>
internal sealed class FaultyScopes(IServiceScopeFactory inner, Func<int, bool> fails) : IServiceScopeFactory
{
    private int _count;

    public IServiceScope CreateScope() =>
        fails(Interlocked.Increment(ref _count)) ? throw new InvalidOperationException("DB giả lập hỏng") : inner.CreateScope();
}

internal sealed class FaultyOptions(int failures) : IOptions<PairSelectionOptions>
{
    private int _left = failures;

    public PairSelectionOptions Value => Interlocked.Decrement(ref _left) >= 0
        ? throw new InvalidOperationException("lỗi xử lý giả lập")
        : new PairSelectionOptions();
}

/// <summary>Chạy ScanWorker trực tiếp trên database của test, không cần host web.</summary>
internal sealed class WorkerHarness : IAsyncDisposable
{
    private readonly ServiceProvider _provider;
    private readonly ScanWorker _worker;
    private readonly TestDatabase _db;

    public ScanQueue Queue { get; } = new();
    public LogSink Logs { get; } = new();

    public WorkerHarness(TestDatabase db, IPairChecker? checker = null, IOptions<PairSelectionOptions>? options = null,
        AiTemplateDetector? detector = null, Func<int, bool>? failingScope = null)
    {
        _db = db;
        var services = new ServiceCollection();
        services.AddLogging(l => l.AddProvider(Logs));
        services.AddScoped(_ => db.Context());
        services.AddSingleton(checker ?? new FakePairChecker());
        services.AddSingleton(options ?? Options.Create(new PairSelectionOptions()));
        if (detector != null) services.AddSingleton(detector);
        _provider = services.BuildServiceProvider();

        IServiceScopeFactory scopes = _provider.GetRequiredService<IServiceScopeFactory>();
        if (failingScope != null) scopes = new FaultyScopes(scopes, failingScope);
        _worker = new ScanWorker(scopes, Queue, _provider.GetRequiredService<ILogger<ScanWorker>>());
    }

    public Task StartAsync() => _worker.StartAsync(CancellationToken.None);
    public Task StopAsync() => _worker.StopAsync(CancellationToken.None);
    public Task? Execution => _worker.ExecuteTask;

    public async Task<Scan> LoadAsync(Guid id)
    {
        await using var ctx = _db.Context();
        return await ctx.Scans.Include(s => s.Submissions).Include(s => s.PairMatches).SingleAsync(s => s.Id == id);
    }

    public Task WaitForAsync(Guid id, ScanStatus status) => Data.WaitUntilAsync(
        async () => (await LoadAsync(id)).Status == status, $"scan chuyển sang {status}");

    public async ValueTask DisposeAsync()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await _worker.StopAsync(deadline.Token);
        await _provider.DisposeAsync();
    }
}

internal static class WorkerData
{
    /// <summary>Một cặp giống hệt (a, a2), một cặp vùng xám với a (nếu chọn mọi mức) và một bài trống.</summary>
    public static Scan NewScan(ScanStatus status = ScanStatus.Processing)
    {
        var scan = Data.Scan(status);
        scan.AddSubmission("a", Data.Sum);
        scan.AddSubmission("b", Data.SumPlus);
        scan.AddSubmission("blank", "# chỉ có comment\n");
        return scan;
    }

    public static IOptions<PairSelectionOptions> SelectAll =>
        Options.Create(new PairSelectionOptions { MinSimilarity = 0, MaxSimilarity = 101 });
}

/// <summary>W01: hàng đợi và nạp lại.</summary>
[Collection(PostgresCollection.Name)]
public class ScanQueueTests(PostgresFixture pg)
{
    [Fact]
    public async Task Queue_IsFifo_AndCancelEndsReading()
    {
        var queue = new ScanQueue();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        queue.Enqueue(first);
        queue.Enqueue(second);
        using var cts = new CancellationTokenSource();
        var read = new List<Guid>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var id in queue.ReadAllAsync(cts.Token))
            {
                read.Add(id);
                if (read.Count == 2) cts.CancelAfter(50);
            }
        }).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal([first, second], read);
    }

    [Fact]
    public async Task Startup_RequeuesOnlyUnfinishedApiScans()
    {
        await using var db = await pg.CreateDatabaseAsync();
        var queued = WorkerData.NewScan(ScanStatus.Queued);
        var processing = WorkerData.NewScan();
        var done = WorkerData.NewScan(ScanStatus.Done);
        var failed = WorkerData.NewScan(ScanStatus.Failed);
        var upload = WorkerData.NewScan();
        upload.Source = ScanSource.Upload;
        await db.SaveAsync(queued, processing, done, failed, upload);

        await using var harness = new WorkerHarness(db);
        await harness.StartAsync();
        await harness.WaitForAsync(queued.Id, ScanStatus.Done);
        await harness.WaitForAsync(processing.Id, ScanStatus.Done);
        // Gửi thêm một việc làm mốc: xong mốc này nghĩa là mọi việc nạp lại đã được xử lý
        var marker = WorkerData.NewScan();
        await db.SaveAsync(marker);
        harness.Queue.Enqueue(marker.Id);
        await harness.WaitForAsync(marker.Id, ScanStatus.Done);

        Assert.Null((await harness.LoadAsync(done.Id)).StartedAt);
        Assert.Equal(ScanStatus.Failed, (await harness.LoadAsync(failed.Id)).Status);
        Assert.Equal(ScanStatus.Processing, (await harness.LoadAsync(upload.Id)).Status);
    }

    [Fact]
    public async Task StartupQueryFailure_IsLogged_AndWorkerStillTakesJobs()
    {
        await using var db = await pg.CreateDatabaseAsync();
        await using var harness = new WorkerHarness(db, failingScope: n => n == 1);
        await harness.StartAsync();
        var scan = WorkerData.NewScan();
        await db.SaveAsync(scan);

        harness.Queue.Enqueue(scan.Id);

        await harness.WaitForAsync(scan.Id, ScanStatus.Done);
        Assert.True(harness.Logs.Contains("Không nạp lại được"));
    }
}

/// <summary>W02: xử lý một scan.</summary>
[Collection(PostgresCollection.Name)]
public class ScanProcessingTests(PostgresFixture pg)
{
    [Fact]
    public async Task ProcessesScan_SetsFlagsConfigTimes_AndCallsCheckerOnlyForSelectedPairs()
    {
        await using var db = await pg.CreateDatabaseAsync();
        var scan = WorkerData.NewScan();
        scan.AddSubmission("a2", Data.Sum); // giống hệt a -> không gửi AI
        var checker = StubChecker.Returns(true);
        await using var harness = new WorkerHarness(db, checker, WorkerData.SelectAll);
        await db.SaveAsync(scan);

        await harness.StartAsync();
        await harness.WaitForAsync(scan.Id, ScanStatus.Done);

        var stored = await harness.LoadAsync(scan.Id);
        Assert.Equal(["blank"], stored.Submissions.Where(s => s.ParseFailed).Select(s => s.ExternalId));
        Assert.True(stored.StartedAt <= stored.FinishedAt);
        var config = JsonDocument.Parse(stored.PipelineConfig!).RootElement;
        Assert.Equal((8, 4), (config.GetProperty("k").GetInt32(), config.GetProperty("w").GetInt32()));
        Assert.Equal(1, config.GetProperty("skipped").GetArrayLength());

        Assert.Equal(3, stored.PairMatches.Count);
        Assert.Equal(2, checker.Requests.Count);
        var identical = Assert.Single(stored.PairMatches, p => p.Layer1Score == 100);
        Assert.Equal((AiStatus.Skipped, RiskLevel.High), (identical.AiStatus, identical.RiskLevel!.Value));
        Assert.StartsWith("Hai bài giống nhau 100", identical.AiExplanation);
        Assert.All(stored.PairMatches.Where(p => p != identical), p => Assert.Equal(AiStatus.Done, p.AiStatus));
    }

    [Fact]
    public async Task EveryAiRequest_CarriesRawCodeOfWholeScan_ForClassFrequencyTool()
    {
        await using var db = await pg.CreateDatabaseAsync();
        var scan = WorkerData.NewScan();
        var checker = StubChecker.Returns(true);
        await using var harness = new WorkerHarness(db, checker, WorkerData.SelectAll);
        await db.SaveAsync(scan);

        await harness.StartAsync();
        await harness.WaitForAsync(scan.Id, ScanStatus.Done);

        var expected = scan.Submissions.Select(s => (s.ExternalId, s.SourceCode)).Order().ToList();
        Assert.NotEmpty(checker.Requests);
        Assert.All(checker.Requests, r =>
            Assert.Equal(expected, r.ClassSubmissions!.Select(s => (s.SubmissionId, s.SourceCode)).Order().ToList()));
    }

    // Cả ba cặp phải cùng đang chấm thì mới xong; cặp xong trước không được ghi nhầm vào cặp khác
    [Fact]
    public async Task AiChecksPairsInParallel_AndEachResultGoesToItsOwnPair()
    {
        await using var db = await pg.CreateDatabaseAsync();
        var scan = WorkerData.NewScan();
        scan.AddSubmission("c", Data.SumPlus + "\nprint(1, 2, 3)\n");
        var together = new TaskCompletionSource();
        var arrived = 0;
        var checker = new StubChecker(async (r, ct) =>
        {
            var order = Interlocked.Increment(ref arrived);
            if (order == 3) together.TrySetResult();
            await together.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            await Task.Delay((3 - order) * 50, ct); // cặp vào trước xong sau
            return new PairCheckResult(true, "low", [], [], $"{r.NameA}|{r.NameB}", "v4", 1);
        });
        await using var harness = new WorkerHarness(db, checker, WorkerData.SelectAll);
        await db.SaveAsync(scan);

        await harness.StartAsync();
        await harness.WaitForAsync(scan.Id, ScanStatus.Done);

        var stored = await harness.LoadAsync(scan.Id);
        var names = stored.Submissions.ToDictionary(s => s.Id, s => s.ExternalId);
        Assert.Equal(3, stored.PairMatches.Count);
        Assert.All(stored.PairMatches, p => Assert.Equal((AiStatus.Done, $"{names[p.SubmissionAId]}|{names[p.SubmissionBId]}"),
            (p.AiStatus, p.AiExplanation)));
    }

    [Fact]
    public async Task UnfinishedScanWithOldPairs_IsRebuiltWithoutDuplicates_DoneAndUnknownIdsAreIgnored()
    {
        await using var db = await pg.CreateDatabaseAsync();
        var scan = WorkerData.NewScan();
        var subs = scan.Submissions.ToDictionary(s => s.ExternalId);
        var oldId = scan.AddPair(subs["a"], subs["blank"], 12.34m).Id;
        await using var harness = new WorkerHarness(db);
        await db.SaveAsync(scan);

        await harness.StartAsync();
        await harness.WaitForAsync(scan.Id, ScanStatus.Done);
        var first = await harness.LoadAsync(scan.Id);
        Assert.NotEqual(oldId, Assert.Single(first.PairMatches).Id);

        harness.Queue.Enqueue(scan.Id);       // đã done
        harness.Queue.Enqueue(Guid.NewGuid()); // không tồn tại
        var marker = WorkerData.NewScan();
        await db.SaveAsync(marker);
        harness.Queue.Enqueue(marker.Id);
        await harness.WaitForAsync(marker.Id, ScanStatus.Done);

        var again = await harness.LoadAsync(scan.Id);
        Assert.Equal(first.StartedAt, again.StartedAt);
        Assert.Equal(first.PairMatches.Single().Id, again.PairMatches.Single().Id);
    }

    // Lượt quét JSON không có file zip, nên cảnh báo phải nhắc trường template_code
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \n")]
    public async Task MissingTemplate_WarnsAboutTemplateCode_NotZip(string? template)
    {
        var warning = Assert.Single(await WarningsAsync(template));

        Assert.Contains("template_code", warning);
        Assert.DoesNotContain("zip", warning, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("template.py", warning);
    }

    [Fact]
    public async Task TemplateFoundInEverySubmission_HasNoWarning()
    {
        Assert.Empty(await WarningsAsync(Data.Sum));
    }

    private async Task<string[]> WarningsAsync(string? template)
    {
        await using var db = await pg.CreateDatabaseAsync();
        var scan = Data.Scan();
        scan.TemplateCode = template;
        scan.AddSubmission("a", Data.Sum + Data.Unrelated);
        scan.AddSubmission("b", Data.Sum + Data.Unrelated);
        await using var harness = new WorkerHarness(db);
        await db.SaveAsync(scan);

        await harness.StartAsync();
        await harness.WaitForAsync(scan.Id, ScanStatus.Done);

        var config = JsonDocument.Parse((await harness.LoadAsync(scan.Id)).PipelineConfig!).RootElement;
        return config.GetProperty("warnings").EnumerateArray().Select(w => w.GetString()!).ToArray();
    }

    [Fact]
    public async Task HostedWorker_EndToEnd_PostThenGet_CppAndPython()
    {
        await using var db = await pg.CreateDatabaseAsync();
        await using var factory = new ApiFactory(db.ConnectionString, runWorker: true);
        var client = factory.Client();

        foreach (var (language, code) in new[] { ("python", Data.Sum), ("cpp", Data.CppSum) })
        {
            var comment = language == "python" ? "# bản sao\n" : "// bản sao\n";
            var created = await (await client.PostAsJsonAsync($"{Data.Base}/scans",
                    Data.ScanBody(language, null, ("goc", code), ("sao", comment + code))))
                .JsonOf(System.Net.HttpStatusCode.Accepted);
            var url = $"{Data.Base}/scans/{created.Text("scan_id")}";

            JsonElement result = default;
            await Data.WaitUntilAsync(async () =>
            {
                result = await (await client.GetAsync(url)).JsonOf();
                return result.Text("status") != "processing";
            }, "scan hoàn tất");

            Assert.Equal("done", result.Text("status"));
            var byId = result.GetProperty("results").EnumerateArray().ToDictionary(r => r.Text("submission_id"));
            Assert.Equal("sao", byId["goc"].Text("matched_with_submission_id"));
            Assert.Equal(100, byId["sao"].GetProperty("max_similarity").GetDouble());
            Assert.Equal("high", byId["sao"].Text("risk_level"));
            // Dòng comment đẩy code của bản sao xuống một dòng
            Assert.Equal(1, byId["goc"].GetProperty("matched_lines")[0].GetProperty("from_line").GetInt32());
            Assert.Equal(2, byId["sao"].GetProperty("matched_lines")[0].GetProperty("from_line").GetInt32());
        }
    }
}

/// <summary>W03: ngưỡng mức nghi vấn và kết quả AI.</summary>
[Collection(PostgresCollection.Name)]
public class RiskTests(PostgresFixture pg)
{
    [Theory]
    [InlineData(49.99, RiskLevel.Low)]
    [InlineData(50, RiskLevel.Medium)]
    [InlineData(69.99, RiskLevel.Medium)]
    [InlineData(70, RiskLevel.High)]
    [InlineData(84.99, RiskLevel.High)]
    [InlineData(85, RiskLevel.High)]
    public void WorkerThresholds(double score, RiskLevel expected)
    {
        Assert.Equal(expected, ScanWorker.RiskFromScore(score));
    }

    [Theory]
    [InlineData(49.99, "low")]
    [InlineData(50, "low")]
    [InlineData(69.99, "low")]
    [InlineData(70, "medium")]
    [InlineData(84.99, "medium")]
    [InlineData(85, "high")]
    public async Task FakeCheckerThresholds(double score, string expected)
    {
        var request = new PairCheckRequest("a", "b", "x", "y", score, [new(1, 2)], [new(3, 4)], null, "cpp");

        var result = await new FakePairChecker().CheckAsync(request);

        Assert.Equal((true, expected, "fake", 0), (result.Success, result.RiskLevel, result.PromptVersion, result.Attempts));
        Assert.Equal(request.SegmentsA, result.MatchedLinesA);
        Assert.Equal(request.SegmentsB, result.MatchedLinesB);
    }

    private async Task<PairMatch> RunSinglePairAsync(StubChecker checker)
    {
        await using var db = await pg.CreateDatabaseAsync();
        var scan = WorkerData.NewScan();
        await using var harness = new WorkerHarness(db, checker, WorkerData.SelectAll);
        await db.SaveAsync(scan);

        await harness.StartAsync();
        await harness.WaitForAsync(scan.Id, ScanStatus.Done);

        return Assert.Single((await harness.LoadAsync(scan.Id)).PairMatches);
    }

    [Theory]
    [InlineData("low", RiskLevel.Low)]
    [InlineData("HIGH", RiskLevel.High)]
    public async Task AiSuccess_OverridesRiskAndExplanation(string risk, RiskLevel expected)
    {
        var pair = await RunSinglePairAsync(StubChecker.Returns(true, risk));

        Assert.Equal((AiStatus.Done, expected, "AI nói"), (pair.AiStatus, pair.RiskLevel!.Value, pair.AiExplanation));
    }

    [Fact]
    public async Task AiUnknownRisk_KeepsScoreBasedRisk()
    {
        var pair = await RunSinglePairAsync(StubChecker.Returns(true, "rất cao"));

        Assert.Equal(ScanWorker.RiskFromScore((double)pair.Layer1Score), pair.RiskLevel);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AiFailure_KeepsLayer1Result_AndScanIsDone(bool throws)
    {
        var checker = throws
            ? new StubChecker((_, _) => throw new HttpRequestException("mất mạng"))
            : StubChecker.Returns(false);

        var pair = await RunSinglePairAsync(checker);

        Assert.Equal(AiStatus.Failed, pair.AiStatus);
        Assert.Equal(ScanWorker.RiskFromScore((double)pair.Layer1Score), pair.RiskLevel);
        Assert.StartsWith("Hai bài giống nhau", pair.AiExplanation);
    }
}

/// <summary>Log vận hành: đủ để biết lượt quét chạy tới đâu và cặp nào lỗi, không lộ mã bài nộp.</summary>
[Collection(PostgresCollection.Name)]
public class ScanLogTests(PostgresFixture pg)
{
    private async Task<(Scan Scan, List<(LogLevel Level, string Message)> Logs)> RunAsync(StubChecker checker, Scan? scan = null)
    {
        await using var db = await pg.CreateDatabaseAsync();
        scan ??= WorkerData.NewScan();
        await using var harness = new WorkerHarness(db, checker, WorkerData.SelectAll);
        await db.SaveAsync(scan);
        await harness.StartAsync();
        await Data.WaitUntilAsync(() => Task.FromResult(harness.Logs.Contains("Xong lượt quét")), "log xong lượt quét");
        return (await harness.LoadAsync(scan.Id), harness.Logs.Entries.ToList());
    }

    [Fact]
    public async Task Scan_LogsStartAndSummary()
    {
        var (scan, logs) = await RunAsync(StubChecker.Returns(true));

        Assert.Contains(logs, l => l.Message.StartsWith($"Bắt đầu lượt quét {scan.PublicId} ({scan.Id}, Api): 3 bài"));
        Assert.Contains(logs, l => l.Message.StartsWith($"Xong lượt quét {scan.PublicId}: ") && l.Message.Contains("AI chấm được 1 cặp, lỗi 0 cặp"));
        Assert.Contains(logs, l => l.Message == $"{scan.PublicId}: AI đang đánh giá 1 cặp");
        Assert.DoesNotContain(logs, l => l.Message.Contains("gần xong"));
    }

    // 4 bài -> 6 cặp: báo một lần khi được 5/6 cặp (từ 80%)
    [Fact]
    public async Task Scan_LogsNearlyDoneOnce()
    {
        var scan = Data.Scan(ScanStatus.Processing);
        for (var i = 0; i < 4; i++) scan.AddSubmission($"s{i}", Data.Sum + string.Concat(Enumerable.Repeat("print(1)\n", i)));

        var (_, logs) = await RunAsync(StubChecker.Returns(true), scan);

        var messages = logs.Select(l => l.Message).ToList();
        Assert.Contains($"{scan.PublicId}: AI đang đánh giá 6 cặp", messages);
        Assert.Single(messages, m => m == $"{scan.PublicId}: gần xong, AI đã đánh giá 5/6 cặp");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailedPair_LogsPairIdAndShortReason_WithoutSubmissionNames(bool throws)
    {
        var reason = "AI hỏng\r\nFAKE " + new string('x', 5000);
        var checker = new StubChecker((_, _) => throws
            ? throw new InvalidOperationException(reason)
            : Task.FromResult(new PairCheckResult(false, "", [], [], "", "v4", 3, reason)));

        var (scan, logs) = await RunAsync(checker);

        var warning = Assert.Single(logs, l => l.Level == LogLevel.Warning).Message;
        Assert.Contains($"cặp {Assert.Single(scan.PairMatches).Id} của {scan.PublicId}", warning);
        Assert.Contains("AI hỏng", warning);
        Assert.DoesNotContain("a/b", warning);
        Assert.DoesNotContain('\n', warning);
        Assert.True(warning.Length < 500);
        Assert.Contains(logs, l => l.Message.Contains("AI chấm được 0 cặp, lỗi 1 cặp"));
    }
}

/// <summary>W04: lỗi xử lý và dừng host.</summary>
[Collection(PostgresCollection.Name)]
public class ScanFailureTests(PostgresFixture pg)
{
    [Fact]
    public async Task ProcessingError_MarksFailed_AndNextJobStillRuns()
    {
        await using var db = await pg.CreateDatabaseAsync();
        await using var harness = new WorkerHarness(db, options: new FaultyOptions(1));
        // Lưu scan lỗi trước khi chạy để bước nạp lại lúc khởi động đưa đúng nó vào hàng đợi, thứ tự luôn cố định
        var bad = WorkerData.NewScan();
        await db.SaveAsync(bad);
        await harness.StartAsync();
        await harness.WaitForAsync(bad.Id, ScanStatus.Failed);

        var good = WorkerData.NewScan();
        await db.SaveAsync(good);
        harness.Queue.Enqueue(good.Id);
        await harness.WaitForAsync(good.Id, ScanStatus.Done);

        var failed = await harness.LoadAsync(bad.Id);
        Assert.Equal((ScanStatus.Failed, "lỗi xử lý giả lập"), (failed.Status, failed.ErrorMessage));
        Assert.NotNull(failed.FinishedAt);
        Assert.Empty(failed.PairMatches);
    }

    [Fact]
    public async Task SaveError_DoesNotStorePartialResult()
    {
        await using var db = await pg.CreateDatabaseAsync();
        // Ký tự NUL bị PostgreSQL từ chối, làm lần ghi kết quả thất bại
        await using var harness = new WorkerHarness(db, StubChecker.Returns(true, explanation: "a\0b"), WorkerData.SelectAll);
        await harness.StartAsync();
        var scan = WorkerData.NewScan();
        await db.SaveAsync(scan);

        harness.Queue.Enqueue(scan.Id);
        await harness.WaitForAsync(scan.Id, ScanStatus.Failed);

        var stored = await harness.LoadAsync(scan.Id);
        Assert.Empty(stored.PairMatches);
        Assert.All(stored.Submissions, s => Assert.False(s.ParseFailed));
    }

    [Fact]
    public async Task FailingToWriteFailedStatus_IsLogged_AndWorkerContinues()
    {
        await using var db = await pg.CreateDatabaseAsync();
        // Scope 1: nạp lại lúc khởi động, 2: xử lý scan lỗi, 3: ghi trạng thái failed
        await using var harness = new WorkerHarness(db, options: new FaultyOptions(1), failingScope: n => n == 3);
        // Lưu scan lỗi trước khi chạy để bước nạp lại lúc khởi động đưa đúng nó vào hàng đợi, thứ tự luôn cố định
        var bad = WorkerData.NewScan();
        await db.SaveAsync(bad);
        await harness.StartAsync();
        await Data.WaitUntilAsync(() => Task.FromResult(harness.Logs.Contains("Không ghi được trạng thái failed")), "lỗi ghi trạng thái");

        var good = WorkerData.NewScan();
        await db.SaveAsync(good);
        harness.Queue.Enqueue(good.Id);
        await harness.WaitForAsync(good.Id, ScanStatus.Done);

        Assert.True(harness.Logs.Contains("Không ghi được trạng thái failed"));
        Assert.Equal(ScanStatus.Processing, (await harness.LoadAsync(bad.Id)).Status);
    }

    [Fact]
    public async Task StopDuringProcessing_IsNotABusinessFailure_AndIsRequeuedNextStart()
    {
        await using var db = await pg.CreateDatabaseAsync();
        var entered = new TaskCompletionSource();
        var blocking = new StubChecker(async (_, ct) =>
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, ct);
            throw new InvalidOperationException("không tới đây");
        });
        var scan = WorkerData.NewScan();
        await db.SaveAsync(scan);

        await using (var first = new WorkerHarness(db, blocking, WorkerData.SelectAll))
        {
            await first.StartAsync();
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(30));
            await first.StopAsync();

            var interrupted = await first.LoadAsync(scan.Id);
            Assert.Equal((ScanStatus.Processing, null), (interrupted.Status, interrupted.ErrorMessage));
        }

        await using var second = new WorkerHarness(db, options: WorkerData.SelectAll);
        await second.StartAsync();
        await second.WaitForAsync(scan.Id, ScanStatus.Done);
        Assert.Single((await second.LoadAsync(scan.Id)).PairMatches);
    }

    // AI hết giờ (HttpClient ném TaskCanceledException) trong bước tìm template
    [Fact]
    public async Task AiTimeoutDuringTemplateDetection_KeepsFileAndFinishesScan()
    {
        await using var db = await pg.CreateDatabaseAsync();
        var ai = new StubAi(_ => throw new TaskCanceledException("AI hết giờ", new TimeoutException()));
        var detector = new AiTemplateDetector(new AiProviderClient(new HttpClient(ai), new AiProviderOptions { ApiKey = "test-key", BaseUrl = "https://ai.test/v1", Model = "test-model" }));
        await using var harness = new WorkerHarness(db, detector: detector);
        await harness.StartAsync();
        var scan = WorkerData.NewScan();
        scan.TemplateCode = "import heapq\nfrom collections import deque, Counter, defaultdict\n";
        await db.SaveAsync(scan);

        harness.Queue.Enqueue(scan.Id);
        await Data.WaitUntilAsync(async () => harness.Execution!.IsCompleted
            || (await harness.LoadAsync(scan.Id)).Status != ScanStatus.Processing, "worker xử lý xong", seconds: 15);

        Assert.False(harness.Execution!.IsCompleted, "Worker đã dừng");
        Assert.Equal(ScanStatus.Done, (await harness.LoadAsync(scan.Id)).Status);
    }
}
