using CodeSimilarity.Api.Scanning;

namespace CodeSimilarity.Api.Tests;

public class ScanQueueTests
{
    [Fact]
    public async Task DequeuesInEnqueueOrder()
    {
        var queue = new ScanQueue();
        var expected = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToList();
        expected.ForEach(queue.Enqueue);

        Assert.Equal(expected, await TakeAsync(queue, expected.Count));
    }

    [Fact]
    public async Task WaitingReaderReceivesLaterWork()
    {
        var queue = new ScanQueue();
        var reading = TakeAsync(queue, 1);
        Assert.False(reading.IsCompleted);

        var id = Guid.NewGuid();
        queue.Enqueue(id);

        Assert.Equal([id], await reading);
    }

    private static async Task<List<Guid>> TakeAsync(ScanQueue queue, int count)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var ids = new List<Guid>();
        await foreach (var id in queue.DequeueAllAsync(timeout.Token))
        {
            ids.Add(id);
            if (ids.Count == count)
            {
                break;
            }
        }

        return ids;
    }
}
