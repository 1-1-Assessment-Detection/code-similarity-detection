using System.Net;
using System.Text;
using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>Tự giảm số lượt gọi AI cùng lúc khi AI báo bận, rồi tăng dần lại khi ổn.</summary>
public class AiCallGateTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    private static async Task<List<int>> EnterAsync(AiCallGate gate, int count)
    {
        var rounds = new List<int>();
        for (var i = 0; i < count; i++) rounds.Add(await gate.EnterAsync().WaitAsync(Deadline));
        return rounds;
    }

    private static async Task SucceedAsync(AiCallGate gate, int times)
    {
        for (var i = 0; i < times; i++) gate.Exit((await EnterAsync(gate, 1))[0], AiCallOutcome.Ok);
    }

    private static async Task BusyAsync(AiCallGate gate) => gate.Exit((await EnterAsync(gate, 1))[0], AiCallOutcome.Busy);

    [Fact]
    public async Task CallsOverTheLimit_WaitForAFreeSlot()
    {
        var gate = new AiCallGate(2);
        var rounds = await EnterAsync(gate, 2);

        var third = gate.EnterAsync();
        Assert.False(third.IsCompleted);

        gate.Exit(rounds[0], AiCallOutcome.Ok);
        await third.WaitAsync(Deadline);
    }

    // 8 lượt cùng bị báo bận là một lần quá tải, không phải tám lần
    [Fact]
    public async Task CallsBusyTogether_HalveTheLimitOnce()
    {
        var gate = new AiCallGate(8);
        foreach (var round in await EnterAsync(gate, 8)) gate.Exit(round, AiCallOutcome.Busy);

        Assert.Equal(4, gate.Limit);
    }

    [Fact]
    public async Task StillBusy_KeepsHalving_ButNeverBelowOne()
    {
        var gate = new AiCallGate(8);
        var limits = new List<int>();
        for (var i = 0; i < 4; i++)
        {
            await BusyAsync(gate);
            limits.Add(gate.Limit);
        }

        Assert.Equal([4, 2, 1, 1], limits);
    }

    [Fact]
    public async Task AfterHalving_NewCallsWaitUntilRunningDropsBelowTheNewLimit()
    {
        var gate = new AiCallGate(4);
        var rounds = await EnterAsync(gate, 4);
        gate.Exit(rounds[0], AiCallOutcome.Busy); // còn 3 lượt đang chạy, mức mới là 2

        var next = gate.EnterAsync();
        gate.Exit(rounds[1], AiCallOutcome.Ok);
        Assert.False(next.IsCompleted);

        gate.Exit(rounds[2], AiCallOutcome.Ok);
        await next.WaitAsync(Deadline);
    }

    [Fact]
    public async Task EnoughSuccesses_GrowByOne_UpToTheMaximum()
    {
        var gate = new AiCallGate(4);
        await BusyAsync(gate);

        await SucceedAsync(gate, AiCallGate.SuccessesToGrow - 1);
        Assert.Equal(2, gate.Limit);
        await SucceedAsync(gate, 1);
        Assert.Equal(3, gate.Limit);

        await SucceedAsync(gate, AiCallGate.SuccessesToGrow * 5);
        Assert.Equal(4, gate.Limit);
    }

    [Fact]
    public async Task OtherErrors_DoNotChangeTheLimit()
    {
        var gate = new AiCallGate(4);
        foreach (var round in await EnterAsync(gate, 4)) gate.Exit(round, AiCallOutcome.OtherError);

        Assert.Equal(4, gate.Limit);
        await EnterAsync(gate, 4);
    }

    [Fact]
    public async Task CancelledWait_DoesNotTakeASlot()
    {
        var gate = new AiCallGate(1);
        var first = (await EnterAsync(gate, 1))[0];
        using var cts = new CancellationTokenSource();
        var cancelled = gate.EnterAsync(cts.Token);
        var next = gate.EnterAsync();

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled.WaitAsync(Deadline));
        gate.Exit(first, AiCallOutcome.Ok);

        await next.WaitAsync(Deadline);
    }

    [Fact]
    public async Task LimitChanged_ReportsEachChange_AndBusyAtTheLowestLimit()
    {
        var gate = new AiCallGate(2);
        var changes = new List<(int From, int To)>();
        gate.LimitChanged = (from, to) => changes.Add((from, to));

        foreach (var round in await EnterAsync(gate, 2)) gate.Exit(round, AiCallOutcome.Busy);
        await BusyAsync(gate);
        await SucceedAsync(gate, AiCallGate.SuccessesToGrow * 2);

        Assert.Equal([(2, 1), (1, 1), (1, 2)], changes);
    }

    private sealed class Server(Func<int, Task<HttpStatusCode>> reply) : HttpMessageHandler
    {
        private int _count, _running;
        public int MostAtOnce;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var running = Interlocked.Increment(ref _running);
            lock (this) MostAtOnce = Math.Max(MostAtOnce, running);
            try
            {
                return new HttpResponseMessage(await reply(Interlocked.Increment(ref _count)))
                {
                    Content = new StringContent("""{"choices":[{"message":{"role":"assistant","content":"ok"}}]}""", Encoding.UTF8, "application/json")
                };
            }
            finally { Interlocked.Decrement(ref _running); }
        }
    }

    private static AiProviderOptions Options(int workers, params TimeSpan[] retryDelays) =>
        new() { ApiKey = "k", BaseUrl = "https://ai.test/v1", Model = "m", Workers = workers, BusyRetryDelays = retryDelays };

    // Tìm code mẫu và chấm cặp dùng hai client khác nhau nhưng chung cấu hình, nên phải chung một giới hạn
    [Fact]
    public async Task ClientsSharingOptions_ShareOneLimit()
    {
        var server = new Server(async _ => { await Task.Delay(30); return HttpStatusCode.OK; });
        var options = Options(workers: 2);
        var clients = new[] { new AiProviderClient(new HttpClient(server), options), new AiProviderClient(new HttpClient(server), options) };

        await Task.WhenAll(Enumerable.Range(0, 8).Select(i => clients[i % 2].ChatAsync("s", "u"))).WaitAsync(Deadline);

        Assert.Equal(2, server.MostAtOnce);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task ClientToldBusy_LowersTheLimit(HttpStatusCode busy)
    {
        var options = Options(workers: 8, TimeSpan.Zero);
        var client = new AiProviderClient(new HttpClient(new Server(n => Task.FromResult(n == 1 ? busy : HttpStatusCode.OK))), options);

        await client.ChatAsync("s", "u").WaitAsync(Deadline);

        Assert.Equal(4, options.Gate.Limit);
    }

    [Fact]
    public async Task ClientFailingForAnotherReason_KeepsTheLimit_AndFreesTheSlot()
    {
        var options = Options(workers: 1);
        var client = new AiProviderClient(new HttpClient(new Server(n => Task.FromResult(n == 1 ? HttpStatusCode.Unauthorized : HttpStatusCode.OK))), options);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.ChatAsync("s", "u").WaitAsync(Deadline));

        Assert.Equal("ok", await client.ChatAsync("s", "u").WaitAsync(Deadline));
        Assert.Equal(1, options.Gate.Limit);
    }

    // Đang chờ để gửi lại thì nhường chỗ cho lượt khác
    [Fact]
    public async Task WaitingToRetry_DoesNotHoldASlot()
    {
        var options = Options(workers: 1, TimeSpan.FromMinutes(1));
        var client = new AiProviderClient(new HttpClient(new Server(n => Task.FromResult(n == 1 ? HttpStatusCode.TooManyRequests : HttpStatusCode.OK))), options);
        using var stop = new CancellationTokenSource();
        var waiting = client.ChatAsync("s", "u", cancellationToken: stop.Token);

        Assert.Equal("ok", await client.ChatAsync("s", "u").WaitAsync(Deadline));

        stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
    }
}
