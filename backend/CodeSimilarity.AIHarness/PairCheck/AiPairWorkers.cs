using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace CodeSimilarity.AIHarness;

/// <param name="Index">Vị trí của cặp trong danh sách đã giao.</param>
/// <param name="Result">Kết quả chấm; null nếu lúc chấm bị lỗi, khi đó xem <paramref name="Error"/>.</param>
public sealed record AiPairOutcome(int Index, PairCheckResult? Result, Exception? Error);

/// <summary>
/// Chia các cặp của một lượt quét cho nhiều worker AI cùng chấm: worker nào rảnh thì lấy cặp tiếp theo.
/// </summary>
public static class AiPairWorkers
{
    /// <summary>Đã đo 9router với 3, 4, 6, 8 lượt cùng lúc đều không lỗi. AI báo bận thì <see cref="AiCallGate"/> tự giảm.</summary>
    public const int DefaultWorkers = 8;

    /// <summary>
    /// Trả từng kết quả ngay khi chấm xong (cặp nào xong trước ra trước), lần lượt từng cái một nên bên gọi ghi DB được an toàn.
    /// Một cặp lỗi không ảnh hưởng cặp khác. Bên gọi dừng giữa chừng thì các cặp đang chấm bị hủy.
    /// </summary>
    /// <param name="checker">Được nhiều worker dùng cùng lúc.</param>
    public static async IAsyncEnumerable<AiPairOutcome> CheckAllAsync(IPairChecker checker, IReadOnlyList<PairCheckRequest> requests,
        int workers = DefaultWorkers, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var finished = Channel.CreateUnbounded<AiPairOutcome>();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        //<summary>Parallel.ForEachAsync là công cụ có sẵn của .NET, tự tạo worker và phát cặp</summary>
        var options = new ParallelOptions { MaxDegreeOfParallelism = workers, CancellationToken = stop.Token };
        var working = Parallel.ForEachAsync(Enumerable.Range(0, requests.Count), options, async (i, ct) =>
        {
            AiPairOutcome outcome;
            try { outcome = new AiPairOutcome(i, await checker.CheckAsync(requests[i], ct), null); }
            catch (Exception ex) when (!ct.IsCancellationRequested) { outcome = new AiPairOutcome(i, null, ex); }
            finished.Writer.TryWrite(outcome);
        });

        try
        {
            // Mỗi cặp luôn cho đúng một kết quả, trừ khi bị hủy (khi đó lệnh đọc cũng bị hủy)
            for (var left = requests.Count; left > 0; left--)
                yield return await finished.Reader.ReadAsync(cancellationToken);
        }
        finally
        {
            stop.Cancel();
            await working.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }
}
