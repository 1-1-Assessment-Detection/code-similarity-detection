using CodeSimilarity.AIHarness;

namespace CodeSimilarity.AiHarness.Tests;

/// <summary>Nhiều worker cùng chấm các cặp của một lượt quét.</summary>
public class AiPairWorkersTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    private sealed class Checker(Func<int, CancellationToken, Task> work) : IPairChecker
    {
        private int _running;
        public int Started;
        public int MostAtOnce;
        public int Workers { get; init; } = AiPairWorkers.DefaultWorkers;

        public async Task<PairCheckResult> CheckAsync(PairCheckRequest request, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref Started);
            var running = Interlocked.Increment(ref _running);
            int seen;
            while (running > (seen = Volatile.Read(ref MostAtOnce))) Interlocked.CompareExchange(ref MostAtOnce, running, seen);
            try
            {
                await work(int.Parse(request.NameA), cancellationToken);
                return new PairCheckResult(true, "low", [], [], request.NameA, "v4", 1);
            }
            finally { Interlocked.Decrement(ref _running); }
        }
    }

    private static List<PairCheckRequest> Pairs(int count) => Enumerable.Range(0, count)
        .Select(i => new PairCheckRequest(i.ToString(), "b", "x", "y", 60, [], [], null, "cpp")).ToList();

    private static async Task<List<AiPairOutcome>> AllAsync(IAsyncEnumerable<AiPairOutcome> outcomes)
    {
        var list = new List<AiPairOutcome>();
        await foreach (var outcome in outcomes) list.Add(outcome);
        return list;
    }

    [Fact]
    public async Task RunsExactlyTheConfiguredNumberAtOnce_AndReturnsEveryPairOnce()
    {
        // Ba cặp đầu chỉ xong khi cả ba cùng đang chạy; chạy lần lượt thì hết giờ
        var three = new TaskCompletionSource();
        var arrived = 0;
        var checker = new Checker(async (_, ct) =>
        {
            if (Interlocked.Increment(ref arrived) == 3) three.TrySetResult();
            await three.Task.WaitAsync(Deadline, ct);
            await Task.Delay(5, ct);
        });

        var outcomes = await AllAsync(AiPairWorkers.CheckAllAsync(checker, Pairs(20), workers: 3));

        Assert.Equal(3, checker.MostAtOnce);
        Assert.All(outcomes, o => Assert.Null(o.Error));
        Assert.Equal(Enumerable.Range(0, 20), outcomes.Select(o => o.Index).Order());
        Assert.All(outcomes, o => Assert.Equal(o.Index.ToString(), o.Result!.Explanation));
    }

    // API chỉ gọi IPairChecker.CheckAllAsync, số worker do bộ chấm tự biết
    [Fact]
    public async Task CheckAllOnTheChecker_UsesItsOwnWorkerCount()
    {
        IPairChecker checker = new Checker((_, ct) => Task.Delay(20, ct)) { Workers = 2 };

        var outcomes = await AllAsync(checker.CheckAllAsync(Pairs(6)));

        Assert.Equal(2, ((Checker)checker).MostAtOnce);
        Assert.Equal(Enumerable.Range(0, 6), outcomes.Select(o => o.Index).Order());
    }

    [Fact]
    public void AiPairChecker_TakesWorkerCountFromConfiguration()
    {
        var options = new AiProviderOptions { ApiKey = "k", BaseUrl = "https://ai.test/v1", Workers = 5 };
        IPairChecker checker = new AiPairChecker(new AiProviderClient(new HttpClient(), options));

        Assert.Equal(5, checker.Workers);
    }

    [Fact]
    public async Task ReturnsAPairAsSoonAsItFinishes_WhileASlowOneIsStillRunning()
    {
        var slow = new TaskCompletionSource();
        var checker = new Checker((i, ct) => i == 0 ? slow.Task.WaitAsync(Deadline, ct) : Task.CompletedTask);
        var order = new List<int>();

        await foreach (var outcome in AiPairWorkers.CheckAllAsync(checker, Pairs(4), workers: 2))
        {
            order.Add(outcome.Index);
            if (order.Count == 3) slow.SetResult();
        }

        Assert.Equal([1, 2, 3, 0], order);
    }

    [Fact]
    public async Task OnePairThrowing_DoesNotAffectTheOthers()
    {
        var checker = new Checker((i, _) => i == 1 ? throw new InvalidOperationException("AI hỏng") : Task.CompletedTask);

        var outcomes = await AllAsync(AiPairWorkers.CheckAllAsync(checker, Pairs(5), workers: 2));

        Assert.Equal(5, outcomes.Count);
        var failed = Assert.Single(outcomes, o => o.Error != null);
        Assert.Equal((1, "AI hỏng"), (failed.Index, failed.Error!.Message));
    }

    [Fact]
    public async Task Cancelling_StopsRunningPairs_AndStartsNoMore()
    {
        using var cts = new CancellationTokenSource();
        var checker = new Checker(async (_, ct) =>
        {
            cts.CancelAfter(20);
            await Task.Delay(Timeout.Infinite, ct);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            AllAsync(AiPairWorkers.CheckAllAsync(checker, Pairs(10), workers: 2, cts.Token)).WaitAsync(Deadline));

        Assert.Equal(2, checker.Started);
    }

    // Người nhận hỏng giữa chừng (vd. lỗi ghi DB): không để worker chạy ngầm tiếp tục gọi AI
    [Fact]
    public async Task ReaderStoppingEarly_CancelsTheRest()
    {
        var cancelled = 0;
        var checker = new Checker(async (i, ct) =>
        {
            if (i == 0) return;
            try { await Task.Delay(Timeout.Infinite, ct); }
            catch (OperationCanceledException) { Interlocked.Increment(ref cancelled); throw; }
        });

        await foreach (var _ in AiPairWorkers.CheckAllAsync(checker, Pairs(10), workers: 3)) break;

        Assert.Equal(checker.Started - 1, cancelled);
        Assert.True(checker.Started < 10);
    }

    [Fact]
    public async Task AiUsageOfEveryWorker_IsAddedToTheMeterOfTheScan()
    {
        using var meter = AiUsageMeter.Start();
        var checker = new Checker(async (_, _) => await new FakeAiProvider().Reply("ok", 10, 5).CreateClient().ChatAsync("s", "u"));

        await AllAsync(AiPairWorkers.CheckAllAsync(checker, Pairs(8), workers: 4));

        Assert.Equal((8, 80, 40), (meter.Summary.RequestCount, meter.Summary.PromptTokens, meter.Summary.CompletionTokens));
    }

    [Fact]
    public async Task NoPairs_ReturnsNothing() =>
        Assert.Empty(await AllAsync(AiPairWorkers.CheckAllAsync(new Checker((_, _) => Task.CompletedTask), [])));
}
