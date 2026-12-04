using System.Diagnostics;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Data.Entities;
using CodeSimilarity.Core.Preprocessing;
using CodeSimilarity.Core.Similarity;
using Microsoft.EntityFrameworkCore;
using PairMatchEntity = CodeSimilarity.Api.Data.Entities.PairMatch;

namespace CodeSimilarity.Api.Scanning;

/// <summary>Runs the layer 1 detector on one scan and stores the matching pairs. AI review is not implemented yet.</summary>
public sealed class ScanProcessor(
    AppDbContext db,
    ISimilarityDetector detector,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<ScanProcessor> logger)
{
    /// <summary>Development only: slows each scan down so that the queue can be observed.</summary>
    private const string DemoDelayKey = "Scanning:DemoDelaySeconds";

    public async Task ProcessAsync(Guid scanId, CancellationToken cancellationToken)
    {
        var scan = await db.Scans.Include(x => x.Submissions)
            .SingleOrDefaultAsync(x => x.Id == scanId, cancellationToken);
        if (scan is null || scan.Status is ScanStatus.Done or ScanStatus.Failed)
        {
            return;
        }

        var timer = Stopwatch.StartNew();
        scan.Status = ScanStatus.Processing;
        scan.StartedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("[QUEUE] {ScanId} started after waiting {WaitedSeconds:F1}s.",
            scan.PublicId, (scan.StartedAt.Value - scan.CreatedAt).TotalSeconds);

        var delaySeconds = environment.IsDevelopment() ? configuration.GetValue<int>(DemoDelayKey) : 0;
        if (delaySeconds > 0)
        {
            logger.LogWarning("[QUEUE] {ScanId} demo delay of {DelaySeconds}s.", scan.PublicId, delaySeconds);
            await Task.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken);
        }

        // Database ids as detector ids: their ordinal order equals the uuid order,
        // which satisfies the submission_a_id < submission_b_id constraint.
        var inputs = scan.Submissions
            .Select(x => new CodeSimilarity.Core.Similarity.Submission(x.Id.ToString(), x.SourceCode))
            .ToList();
        var language = scan.Language == ScanLanguage.Cpp ? SourceLanguage.Cpp : SourceLanguage.Python;
        var pairs = detector.Detect(language, scan.TemplateCode ?? string.Empty, inputs);
        var matchCount = 0;

        foreach (var pair in pairs)
        {
            var score = Math.Round((decimal)pair.SimilarityScore, 2);
            if (score <= 0)
            {
                continue;
            }

            matchCount++;
            db.PairMatches.Add(new PairMatchEntity
            {
                ScanId = scan.Id,
                SubmissionAId = Guid.Parse(pair.SubmissionIdA),
                SubmissionBId = Guid.Parse(pair.SubmissionIdB),
                Layer1Score = score,
                Segments = pair.MatchedRegions.Select(region => new MatchSegment(
                    region.SubmissionA.FromLine, region.SubmissionA.ToLine,
                    region.SubmissionB.FromLine, region.SubmissionB.ToLine)).ToList(),
                AiStatus = AiStatus.Skipped
            });
        }

        // Results and the final status are saved in one transaction, so a rerun never finds partial results.
        scan.Status = ScanStatus.Done;
        scan.FinishedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("[QUEUE] {ScanId} done in {ElapsedSeconds:F1}s: {SubmissionCount} submissions, {MatchCount} matching pairs.",
            scan.PublicId, timer.Elapsed.TotalSeconds, inputs.Count, matchCount);
    }
}
