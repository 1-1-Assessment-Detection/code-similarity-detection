using System.Threading.Channels;

namespace CodeSimilarity.Api.Scanning;

/// <summary>
/// In-memory first-in-first-out queue of scan ids. The database stays the source of truth:
/// <see cref="ScanWorker"/> refills the queue from unfinished scans after a restart.
/// </summary>
public sealed class ScanQueue
{
    private readonly Channel<Guid> channel = Channel.CreateUnbounded<Guid>();

    /// <summary>Scans still waiting; the one being processed is not counted.</summary>
    public int WaitingCount => channel.Reader.Count;

    public void Enqueue(Guid scanId)
    {
        if (!channel.Writer.TryWrite(scanId))
        {
            throw new InvalidOperationException("The scan queue no longer accepts work.");
        }
    }

    /// <summary>Yields ids in the order they were enqueued, waiting while the queue is empty.</summary>
    public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken) =>
        channel.Reader.ReadAllAsync(cancellationToken);
}
