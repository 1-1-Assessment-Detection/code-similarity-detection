using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CodeSimilarity.Api.Tests;

/// <summary>Mức dùng AI trả kèm trong hai API quét.</summary>
[Collection(PostgresCollection.Name)]
public class AiUsageApiTests(PostgresFixture pg) : ApiTestBase(pg)
{
    // Template không có trong bài nào, nên mỗi bài đều phải hỏi AI
    private const string Template = "def khung_de_bai(x, y):\n    return x ** y - y // x\n";

    private ApiFactory AiFactory(StubAi ai, bool runWorker = false) => Factory(runWorker, aiKey: "test-ai-key",
        services: s => s.AddHttpClient<AiProviderClient>().ConfigurePrimaryHttpMessageHandler(() => ai));

    private static StubAi Ai() => new(_ => Task.FromResult(StubAi.Content("""{"status":"not_found","candidate_ids":[]}""")));

    [Fact]
    public async Task PartnerScan_ReturnsAiUsage_WhenDone()
    {
        var ai = Ai();
        var client = AiFactory(ai, runWorker: true).Client();
        var created = await (await client.PostAsJsonAsync($"{Data.Base}/scans",
                Data.ScanBody("python", Template, ("a", Data.Sum), ("b", Data.Unrelated))))
            .JsonOf(HttpStatusCode.Accepted);

        JsonElement result = default;
        await Data.WaitUntilAsync(async () =>
        {
            result = await (await client.GetAsync($"{Data.Base}/scans/{created.Text("scan_id")}")).JsonOf();
            return result.Text("status") != "processing";
        }, "scan hoàn tất");

        var usage = result.GetProperty("ai_usage");
        Assert.True(ai.Calls >= 2);
        Assert.Equal(ai.Calls, usage.GetProperty("request_count").GetInt32());
    }

    // Lượt quét lỗi SAU khi đã gọi AI tìm template: token đã tốn vẫn phải tính, chạy lại thì cộng thêm đúng phần mới gọi
    [Fact]
    public async Task FailedScan_CountsItsTokensOnce_AlsoAfterRetry()
    {
        const int tokensPerCall = 12;
        var ai = new StubAi(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                choices = new[] { new { message = new { role = "assistant", content = """{"status":"not_found","candidate_ids":[]}""" } } },
                usage = new { prompt_tokens = 10, completion_tokens = 2 },
            }),
        }));
        // Ký tự NUL bị PostgreSQL từ chối, làm lần ghi kết quả thất bại, tức là cả lượt quét lỗi
        var explanation = "a\0b";
        var checker = new StubChecker((_, _) => Task.FromResult(new PairCheckResult(true, "high", [], [], explanation, "v4", 1)));
        var factory = Factory(runWorker: true, aiKey: "test-ai-key", services: s =>
        {
            s.AddHttpClient<AiProviderClient>().ConfigurePrimaryHttpMessageHandler(() => ai);
            s.AddSingleton<IPairChecker>(checker);
            s.AddSingleton(WorkerData.SelectAll);
        });
        var owner = Db.SeedUser();
        var (secret, _) = await Db.SeedKeyAsync(owner: owner);
        async Task<long> TokensAsync() => (await (await factory.PortalClient(owner).GetAsync("/api/v1/portal/usage")).JsonOf())
            .GetProperty("totals").GetProperty("ai_tokens").GetInt64();
        async Task<Scan> WaitAsync(ScanStatus status)
        {
            Scan scan = null!;
            await Data.WaitUntilAsync(async () =>
            {
                await using var ctx = Db.Context();
                scan = await ctx.Scans.AsNoTracking().SingleAsync();
                return scan.Status == status;
            }, $"scan chuyển sang {status}");
            return scan;
        }

        await (await factory.Client(secret).PostAsJsonAsync($"{Data.Base}/scans",
            Data.ScanBody("python", Template, ("a", Data.Sum), ("b", Data.SumPlus)))).JsonOf(HttpStatusCode.Accepted);
        var failed = await WaitAsync(ScanStatus.Failed);

        var callsWhenFailed = ai.Calls;
        Assert.True(callsWhenFailed >= 2);
        Assert.Equal(callsWhenFailed * tokensPerCall, await TokensAsync());

        explanation = "AI nói";
        factory.Queue.Enqueue(failed.Id);
        await WaitAsync(ScanStatus.Done);

        Assert.True(ai.Calls > callsWhenFailed);
        Assert.Equal(ai.Calls * tokensPerCall, await TokensAsync());

        // Đã done thì đưa vào hàng đợi lần nữa cũng không đổi số
        factory.Queue.Enqueue(failed.Id);
        await Task.Delay(300);
        Assert.Equal(ai.Calls * tokensPerCall, await TokensAsync());
    }

    [Fact]
    public async Task ZipUpload_ReturnsAiUsage_AndKeepsItWhenReopened()
    {
        var ai = Ai();
        var client = AiFactory(ai).Client();
        var zip = Data.Zip(("template.py", Template), ("a.py", Data.Sum), ("b.py", Data.Unrelated));

        var created = await (await client.PostAsync($"{Data.Base}/analyze", Data.Upload(zip))).JsonOf();
        var reopened = await (await client.GetAsync($"{Data.Base}/analyze/{created.Text("scan_id")}")).JsonOf();

        Assert.Equal(2, ai.Calls);
        Assert.Equal(2, created.GetProperty("ai_usage").GetProperty("request_count").GetInt32());
        Assert.Equal(2, reopened.GetProperty("ai_usage").GetProperty("request_count").GetInt32());
    }
}
