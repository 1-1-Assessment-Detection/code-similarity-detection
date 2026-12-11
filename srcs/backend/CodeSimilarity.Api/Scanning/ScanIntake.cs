using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Data.Entities;

namespace CodeSimilarity.Api.Scanning;

public sealed record NewSubmission(string SubmissionId, string StudentId, string SourceCode);

/// <summary>Stores a new scan with its submissions and puts it in the queue; shared by the JSON API and the zip upload.</summary>
public sealed class ScanIntake(AppDbContext db, ScanQueue queue, ILogger<ScanIntake> logger)
{
    public async Task<Scan> EnqueueAsync(ScanSource source, string assignmentId, ScanLanguage language,
        string? templateCode, IEnumerable<NewSubmission> submissions)
    {
        var scan = new Scan
        {
            PublicId = $"scan_{DateTime.UtcNow:yyyy}_{Guid.NewGuid():N}",
            Source = source,
            AssignmentId = assignmentId,
            Language = language,
            TemplateCode = string.IsNullOrEmpty(templateCode) ? null : templateCode,
            Status = ScanStatus.Queued
        };
        foreach (var submission in submissions)
        {
            scan.Submissions.Add(new Submission
            {
                ExternalId = submission.SubmissionId,
                StudentId = submission.StudentId,
                SourceCode = submission.SourceCode,
                LineCount = CountLines(submission.SourceCode)
            });
        }

        db.Scans.Add(scan);
        // Not tied to the request: a client disconnect must not leave a saved scan outside the queue.
        await db.SaveChangesAsync(CancellationToken.None);
        queue.Enqueue(scan.Id);
        logger.LogInformation("[QUEUE] {ScanId} enqueued from {Source}, waiting: {Waiting}.",
            scan.PublicId, source, queue.WaitingCount);
        return scan;
    }

    public static int CountLines(string source) =>
        source.Length == 0 ? 0 : source.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').Length;
}
