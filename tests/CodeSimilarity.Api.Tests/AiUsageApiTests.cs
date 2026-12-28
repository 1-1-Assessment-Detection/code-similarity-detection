using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CodeSimilarity.AIHarness;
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
