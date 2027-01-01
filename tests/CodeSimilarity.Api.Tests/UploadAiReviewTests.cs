using System.Net.Http.Json;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CodeSimilarity.Api.Tests;

/// <summary>Phiên upload ZIP: cặp vùng xám được AI chấm ở nền.</summary>
[Collection(PostgresCollection.Name)]
public class UploadAiReviewTests(PostgresFixture pg) : ApiTestBase(pg)
{
    private ApiFactory AiFactory(IPairChecker checker, bool runWorker) => Factory(runWorker, services: s =>
    {
        s.AddSingleton(checker);
        s.AddSingleton(WorkerData.SelectAll);
    });

    private static byte[] Zip() => Data.Zip(("a.py", Data.Sum), ("b.py", Data.SumPlus));

    private static async Task<JsonElement> UploadAsync(HttpClient client) =>
        await (await client.PostAsync($"{Data.Base}/analyze", Data.Upload(Zip()))).JsonOf();

    private static async Task<JsonElement> WaitForAiAsync(HttpClient client, string scanId)
    {
        JsonElement result = default;
        await Data.WaitUntilAsync(async () =>
        {
            result = await (await client.GetAsync($"{Data.Base}/analyze/{scanId}")).JsonOf();
            return result.GetProperty("ai_pending").GetInt32() == 0;
        }, "AI chấm xong");
        return result;
    }

    [Fact]
    public async Task Upload_ReturnsPending_ThenAiResult()
    {
        const string raw = """{"risk_level":"low","matched_lines":[],"ai_explanation":"AI giải thích"}""";
        var log = new AiAttemptLog(2, "v2", [], raw, null, 10, 5, 100);
        var rejected = new AiAttemptLog(1, "v2", [], "câu trả lời sai", "lỗi", 10, 5, 100);
        var checker = new StubChecker((_, _) => Task.FromResult(
            new PairCheckResult(true, "low", [], [], "AI giải thích", "v2", 1, AttemptLogs: [rejected, log], SimilarityPercent: 23)));
        var client = AiFactory(checker, runWorker: true).Client();

        var created = await UploadAsync(client);
        var pair = Assert.Single(created.GetProperty("pairs").EnumerateArray());
        Assert.Equal("pending", pair.Text("ai_status"));
        Assert.Equal(JsonValueKind.Null, pair.GetProperty("ai_explanation").ValueKind);
        Assert.Equal(JsonValueKind.Null, pair.GetProperty("ai_score").ValueKind);

        var done = Assert.Single((await WaitForAiAsync(client, created.Text("scan_id"))).GetProperty("pairs").EnumerateArray());
        Assert.Equal(("done", "low", raw), (done.Text("ai_status"), done.Text("risk_level"), done.Text("ai_explanation")));
        Assert.Equal(23, done.GetProperty("ai_score").GetInt32());

        var request = Assert.Single(checker.Requests);
        Assert.NotEmpty(request.SegmentsA);
        // Code gốc cả lớp đi kèm để AI đếm tần suất
        Assert.Equal([Data.Sum, Data.SumPlus], request.ClassSubmissions!.Select(s => s.SourceCode).Order());
        await using var ctx = Db.Context();
        Assert.Equal(2, await ctx.AiAttempts.CountAsync());
    }

    // Một cặp chấm lâu không chặn các cặp khác: cặp xong hiện ngay, cặp chưa xong vẫn là "pending"
    [Fact]
    public async Task FinishedPairs_AreSavedWhileASlowPairIsStillRunning()
    {
        var slow = new TaskCompletionSource();
        var arrived = 0;
        var checker = new StubChecker(async (_, ct) =>
        {
            if (Interlocked.Increment(ref arrived) == 1) await slow.Task.WaitAsync(ct);
            return new PairCheckResult(true, "low", [], [], "AI nói", "v4", 1);
        });
        var client = AiFactory(checker, runWorker: true).Client();
        var zip = Data.Zip(("a.py", Data.Sum), ("b.py", Data.SumPlus), ("c.py", Data.SumPlus + "\nprint(1, 2, 3)\n"));
        var created = await (await client.PostAsync($"{Data.Base}/analyze", Data.Upload(zip))).JsonOf();
        Assert.Equal(3, created.GetProperty("ai_pending").GetInt32());

        JsonElement result = default;
        try
        {
            await Data.WaitUntilAsync(async () =>
            {
                result = await (await client.GetAsync($"{Data.Base}/analyze/{created.Text("scan_id")}")).JsonOf();
                return result.GetProperty("ai_pending").GetInt32() == 1;
            }, "hai cặp nhanh đã lưu", seconds: 10);
        }
        finally { slow.SetResult(); }

        Assert.Equal(["done", "done", "pending"], result.GetProperty("pairs").EnumerateArray().Select(p => p.Text("ai_status")).Order());
        await WaitForAiAsync(client, created.Text("scan_id"));
    }

    [Fact]
    public async Task AiUsageOfAllParallelPairs_IsAddedToTheScan()
    {
        var ai = new StubAi(_ => Task.FromResult(StubAi.Content(
            """{"risk_level":"low","similarity_percent":10,"matched_lines":[],"matched_lines_b":[],"ai_explanation":"Hai bài chỉ giống ở phần quen thuộc."}""")));
        var client = Factory(runWorker: true, aiKey: "test-ai-key", services: s =>
        {
            s.AddHttpClient<AiProviderClient>().ConfigurePrimaryHttpMessageHandler(() => ai);
            s.AddSingleton(WorkerData.SelectAll);
        }).Client();
        var zip = Data.Zip(("a.py", Data.Sum), ("b.py", Data.SumPlus), ("c.py", Data.SumPlus + "\nprint(1, 2, 3)\n"));

        var created = await (await client.PostAsync($"{Data.Base}/analyze", Data.Upload(zip))).JsonOf();
        await WaitForAiAsync(client, created.Text("scan_id"));
        // API đọc phiên quét trước, các cặp sau: đọc lại một lần để chắc chắn thấy số liệu sau cặp cuối
        var result = await (await client.GetAsync($"{Data.Base}/analyze/{created.Text("scan_id")}")).JsonOf();

        Assert.True(ai.Calls >= 3);
        Assert.Equal(ai.Calls, result.GetProperty("ai_usage").GetProperty("request_count").GetInt32());
    }

    [Fact]
    public async Task AiError_MarksPairFailed_AndKeepsScanDone()
    {
        var checker = new StubChecker((_, _) => throw new InvalidOperationException("AI hỏng"));
        var client = AiFactory(checker, runWorker: true).Client();

        var created = await UploadAsync(client);
        var result = await WaitForAiAsync(client, created.Text("scan_id"));

        Assert.Equal("done", result.Text("status"));
        var pair = Assert.Single(result.GetProperty("pairs").EnumerateArray());
        Assert.Equal("failed", pair.Text("ai_status"));
        Assert.Equal(JsonValueKind.Null, pair.GetProperty("ai_score").ValueKind);
    }

    [Fact]
    public async Task Upload_LogsStartAndSummary()
    {
        var factory = AiFactory(StubChecker.Returns(true), runWorker: true);

        var id = (await UploadAsync(factory.Client())).Text("scan_id");

        await Data.WaitUntilAsync(() => Task.FromResult(factory.Logs.Contains($"Xong lượt quét {id}: ")), "log xong lượt quét");
        Assert.True(factory.Logs.Contains($"Bắt đầu lượt quét {id} ("));
        Assert.True(factory.Logs.Contains("AI chấm được 1 cặp, lỗi 0 cặp"));
    }

    [Fact]
    public async Task PendingPairs_AreCheckedAfterRestart()
    {
        var checker = StubChecker.Returns(true);
        var created = await UploadAsync(AiFactory(checker, runWorker: false).Client());
        Assert.Empty(checker.Requests);

        var client = AiFactory(checker, runWorker: true).Client();
        var result = await WaitForAiAsync(client, created.Text("scan_id"));

        Assert.Equal("done", Assert.Single(result.GetProperty("pairs").EnumerateArray()).Text("ai_status"));
    }
}
