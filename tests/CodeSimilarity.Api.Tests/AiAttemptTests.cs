using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Tests;

/// <summary>Log từng lần gọi AI được ghi vào bảng ai_attempts.</summary>
[Collection(PostgresCollection.Name)]
public class AiAttemptTests(PostgresFixture pg)
{
    private static async Task<List<AiAttempt>> RunScanAsync(TestDatabase db, IPairChecker checker)
    {
        await using var harness = new WorkerHarness(db, checker, WorkerData.SelectAll);
        var scan = WorkerData.NewScan();
        await db.SaveAsync(scan);
        harness.Queue.Enqueue(scan.Id);
        await harness.StartAsync();
        await harness.WaitForAsync(scan.Id, ScanStatus.Done);

        await using var ctx = db.Context();
        return await ctx.AiAttempts.OrderBy(a => a.AttemptNo).ToListAsync();
    }

    [Fact]
    public async Task EveryAttempt_IsSaved_EvenWhenAiFails()
    {
        await using var db = await pg.CreateDatabaseAsync();
        // AI luôn trả sai định dạng (kèm ký tự NUL) nên bị thử lại đủ 3 lần
        var ai = new StubAi(_ => Task.FromResult(StubAi.Content("sai\0định dạng")));
        var client = new AiProviderClient(new HttpClient(ai), new AiProviderOptions { ApiKey = "test-key", BaseUrl = "https://ai.test/v1", Model = "test-model" });

        var rows = await RunScanAsync(db, new AiPairChecker(client));

        Assert.Equal([1, 2, 3], rows.Select(r => r.AttemptNo));
        Assert.All(rows, r =>
        {
            Assert.Equal("saiđịnh dạng", r.RawResponse);
            Assert.False(string.IsNullOrEmpty(r.ValidationError));
            Assert.False(string.IsNullOrEmpty(r.PromptVersion));
            Assert.NotNull(r.LatencyMs);
        });
    }

    [Fact]
    public async Task ToolCallsAndTokens_AreSaved()
    {
        await using var db = await pg.CreateDatabaseAsync();
        var log = new AiAttemptLog(1, "v2", [new AiToolCallLog("tool", "{}", "kết quả")], "{}", null, 120, 30, 450);
        var checker = StubChecker.Returns(true);
        var withLog = new StubChecker(async (request, ct) =>
            await checker.CheckAsync(request, ct) with { AttemptLogs = [log] });

        var row = Assert.Single(await RunScanAsync(db, withLog));

        Assert.Equal((120, 30, 450), (row.PromptTokens, row.CompletionTokens, row.LatencyMs));
        Assert.Null(row.ValidationError);
        using var tools = JsonDocument.Parse(row.ToolCalls!);
        Assert.Equal("kết quả", tools.RootElement[0].GetProperty("result").GetString());
    }
}
