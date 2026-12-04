using CodeSimilarity.Api.Authentication;
using CodeSimilarity.Api.Contracts;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Data.Entities;
using CodeSimilarity.Api.Scanning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Controllers;

[ApiController]
[Route("api/v1/similarity/scans")]
[ServiceFilter(typeof(ApiKeyFilter))]
public sealed class ScansController(AppDbContext db, ScanQueue queue, ILogger<ScansController> logger)
    : ControllerBase
{
    private const string Processing = "processing";

    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<ScanAcceptedResponse>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Create(CreateScanRequest request)
    {
        // Required fields are guaranteed by the [ApiController] model validation.
        ScanLanguage? language = request.Language switch
        {
            "python" => ScanLanguage.Python,
            "cpp" => ScanLanguage.Cpp,
            _ => null
        };
        if (language is null)
        {
            ModelState.AddModelError("language", "Must be 'python' or 'cpp'.");
        }

        ValidateSubmissions(request);
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var scan = new Scan
        {
            PublicId = $"scan_{DateTime.UtcNow:yyyy}_{Guid.NewGuid():N}",
            Source = ScanSource.Api,
            AssignmentId = request.AssignmentId,
            Language = language!.Value,
            TemplateCode = string.IsNullOrEmpty(request.TemplateCode) ? null : request.TemplateCode,
            Status = ScanStatus.Queued
        };
        foreach (var submission in request.Submissions!)
        {
            scan.Submissions.Add(new Submission
            {
                ExternalId = submission.SubmissionId!,
                StudentId = submission.StudentId!,
                SourceCode = submission.SourceCode!,
                LineCount = CountLines(submission.SourceCode!)
            });
        }

        db.Scans.Add(scan);
        // Not tied to the request: a client disconnect must not leave a saved scan outside the queue.
        await db.SaveChangesAsync(CancellationToken.None);
        queue.Enqueue(scan.Id);
        logger.LogInformation("[QUEUE] {ScanId} enqueued, waiting: {Waiting}.", scan.PublicId, queue.WaitingCount);

        return Accepted(new ScanAcceptedResponse(scan.PublicId, Processing));
    }

    [HttpGet("{scanId}")]
    [ProducesResponseType<ScanStatusResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(string scanId, CancellationToken cancellationToken)
    {
        var scan = await db.Scans.AsNoTracking()
            .Where(x => x.PublicId == scanId)
            .Select(x => new { x.Id, x.Status })
            .SingleOrDefaultAsync(cancellationToken);
        if (scan is null)
        {
            return NotFound();
        }

        if (scan.Status != ScanStatus.Done)
        {
            var status = scan.Status == ScanStatus.Failed ? "failed" : Processing;
            return Ok(new ScanStatusResponse(scanId, status));
        }

        // Source code is left out: results only need the ids and the matched lines.
        var submissions = await db.Submissions.AsNoTracking()
            .Where(x => x.ScanId == scan.Id)
            .Select(x => new Submission { Id = x.Id, ExternalId = x.ExternalId, StudentId = x.StudentId, SourceCode = "" })
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        var matches = await db.PairMatches.AsNoTracking()
            .Where(x => x.ScanId == scan.Id)
            .ToListAsync(cancellationToken);
        foreach (var match in matches)
        {
            match.SubmissionA = submissions[match.SubmissionAId];
            match.SubmissionB = submissions[match.SubmissionBId];
        }

        return Ok(new ScanStatusResponse(scanId, "done", ScanResultBuilder.Build(matches)));
    }

    private void ValidateSubmissions(CreateScanRequest request)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < request.Submissions!.Count; index++)
        {
            var submission = request.Submissions[index];
            if (submission is null)
            {
                ModelState.AddModelError($"submissions[{index}]", "Must not be null.");
                continue;
            }

            if (!ids.Add(submission.SubmissionId!))
            {
                ModelState.AddModelError($"submissions[{index}].submission_id", "Must be unique within a scan.");
            }

            if (ContainsNull(submission.SubmissionId) || ContainsNull(submission.StudentId) || ContainsNull(submission.SourceCode))
            {
                ModelState.AddModelError($"submissions[{index}]", "Must not contain the NUL character.");
            }
        }

        if (ContainsNull(request.AssignmentId) || ContainsNull(request.TemplateCode))
        {
            ModelState.AddModelError("request", "Must not contain the NUL character.");
        }
    }

    // PostgreSQL text columns cannot store U+0000.
    private static bool ContainsNull(string? value) => value?.Contains('\0') == true;

    private static int CountLines(string source) =>
        source.Length == 0 ? 0 : source.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').Length;
}
