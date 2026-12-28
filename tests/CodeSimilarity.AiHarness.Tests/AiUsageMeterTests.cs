using System.Net;
using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

public class AiUsageMeterTests
{
    [Fact]
    public async Task CountsRequestsAndTokens_IncludingFailedRequest()
    {
        var client = new FakeAiProvider()
            .Reply("a", promptTokens: 100, completionTokens: 20)
            .Reply("b", promptTokens: 50, completionTokens: 10)
            .Fail(HttpStatusCode.InternalServerError)
            .CreateClient();

        using var meter = AiUsageMeter.Start();
        await client.ChatAsync("s", "u");
        await client.ChatAsync("s", "u");
        await Assert.ThrowsAsync<HttpRequestException>(() => client.ChatAsync("s", "u"));

        var usage = meter.Summary;
        Assert.Equal((3, 150, 30, 180), (usage.RequestCount, usage.PromptTokens, usage.CompletionTokens, usage.TotalTokens));
        Assert.True(usage.DurationMs >= 0);
    }

    [Fact]
    public async Task ParallelScans_DoNotShareCounts()
    {
        async Task<AiUsageSummary> Scan(int requests)
        {
            var fake = new FakeAiProvider();
            for (var i = 0; i < requests; i++) fake.Reply("ok");
            var client = fake.CreateClient();

            using var meter = AiUsageMeter.Start();
            for (var i = 0; i < requests; i++)
            {
                await Task.Yield();
                await client.ChatAsync("s", "u");
            }
            return meter.Summary;
        }

        var results = await Task.WhenAll(Scan(2), Scan(5));

        Assert.Equal([2, 5], results.Select(r => r.RequestCount));
    }
}
