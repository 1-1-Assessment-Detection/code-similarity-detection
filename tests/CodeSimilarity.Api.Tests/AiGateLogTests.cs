using CodeSimilarity.AIHarness;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CodeSimilarity.Api.Tests;

/// <summary>AI báo bận thì log của backend phải có, vì log từng request HTTP đã tắt.</summary>
[Collection(PostgresCollection.Name)]
public class AiGateLogTests(PostgresFixture pg) : ApiTestBase(pg)
{
    [Fact]
    public async Task BusyAi_IsLogged()
    {
        var factory = Factory(aiKey: "test-key");
        factory.Client();
        var gate = factory.Services.GetRequiredService<AiProviderOptions>().Gate;

        gate.Exit(await gate.EnterAsync(), AiCallOutcome.Busy);

        Assert.Contains((LogLevel.Warning, "AI báo bận: số lượt gọi cùng lúc 8 -> 4"), factory.Logs.Entries);
    }
}
