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
public sealed class ScansController(AppDbContext db, ScanIntake intake)
    : ControllerBase
{
    private const string Processing = "processing";

    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<ScanAcceptedResponse>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Create(CreateScanRequest request)
    {
        // Required fields are guaranteed by the [ApiController] model validation.
        var language = ApiNames.ParseLanguage(request.Language);
        if (language is null)
        {
            ModelState.AddModelError("language", "Must be 'python' or 'cpp'.");
        }

        ValidateSubmissions(request);
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var scan = await intake.EnqueueAsync(ScanSource.Api, request.AssignmentId!, language!.Value, request.TemplateCode,
            request.Submissions!.Select(x => new NewSubmission(x.SubmissionId!, x.StudentId!, x.SourceCode!)));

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
}
