using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Scanning;

/// <summary>
/// Single consumer of <see cref="ScanQueue"/>: scans run one at a time, oldest first.
/// Only one API instance may run against a database, otherwise instances would pick up each other's scans.
/// </summary>
public sealed class ScanWorker(ScanQueue queue, IServiceScopeFactory scopeFactory, ILogger<ScanWorker> logger)
    : BackgroundService
{
    // Recovery runs before the web server starts, so new requests cannot jump ahead of older scans.
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await RequeueUnfinishedScansAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Detection is CPU bound; do not let it block application startup.
        await Task.Yield();

        await foreach (var scanId in queue.DequeueAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ScanProcessor>().ProcessAsync(scanId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // The scan stays unfinished in the database and is requeued on the next start.
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Scan {ScanId} failed.", scanId);
                await MarkFailedAsync(scanId, exception, stoppingToken);
            }
        }
    }

    private async Task RequeueUnfinishedScansAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var scanIds = await db.Scans
            .Where(scan => scan.Status == ScanStatus.Queued || scan.Status == ScanStatus.Processing)
            .OrderBy(scan => scan.CreatedAt).ThenBy(scan => scan.Id)
            .Select(scan => scan.Id)
            .ToListAsync(cancellationToken);

        foreach (var scanId in scanIds)
        {
            queue.Enqueue(scanId);
        }

        if (scanIds.Count > 0)
        {
            logger.LogInformation("Requeued {Count} unfinished scans.", scanIds.Count);
        }
    }

    private async Task MarkFailedAsync(Guid scanId, Exception cause, CancellationToken cancellationToken)
    {
        try
        {
            // A fresh context: the failed one may still track half-built results.
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var scan = await db.Scans.FindAsync([scanId], cancellationToken);
            if (scan is null)
            {
                return;
            }

            scan.Status = ScanStatus.Failed;
            scan.ErrorMessage = $"{cause.GetType().Name}: {cause.Message}";
            scan.FinishedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Keep the worker alive; the scan is retried after a restart.
            logger.LogError(exception, "Could not mark scan {ScanId} as failed.", scanId);
        }
    }
}
