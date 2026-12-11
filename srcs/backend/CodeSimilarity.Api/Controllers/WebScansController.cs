using CodeSimilarity.Api.Authentication;
using CodeSimilarity.Api.Contracts;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Data.Entities;
using CodeSimilarity.Api.Scanning;
using CodeSimilarity.Api.Uploads;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Controllers;

/// <summary>
/// Internal API for the Nhóm 1.1 web interface: zip upload, scan list, ranking and side-by-side comparison.
/// Separate from <see cref="ScansController"/> so the contract with Nhóm 1.2 stays unchanged.
/// </summary>
[ApiController]
[Route("api/v1/web/scans")]
[ServiceFilter(typeof(ApiKeyFilter))]
public sealed class WebScansController(AppDbContext db, ScanIntake intake) : ControllerBase
{
    private const int DefaultLimit = 50;
    private const int MaxLimit = 200;
    private const int DefaultPairLimit = 500;
    private const int MaxPairLimit = 5000;
    private const int MaxAssignmentIdLength = 64;

    // Leaves room for the form fields and multipart boundaries around the archive.
    private const long MaxRequestBytes = SubmissionArchiveReader.MaxArchiveBytes + 1024 * 1024;

    [HttpGet]
    public async Task<IReadOnlyList<WebScanSummary>> List([FromQuery] int? limit, CancellationToken cancellationToken)
    {
        var take = Math.Clamp(limit ?? DefaultLimit, 1, MaxLimit);
        var rows = await Summaries(db.Scans.AsNoTracking()
                .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Take(take))
            .ToListAsync(cancellationToken);
        return rows.Select(ToSummary).ToList();
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType<ScanAcceptedResponse>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Upload(
        [FromForm(Name = "assignment_id")] string? assignmentId,
        [FromForm(Name = "language")] string? language,
        [FromForm(Name = "template_code")] string? templateCode,
        // Bound from the "file" form field by its name; Swashbuckle rejects [FromForm] on IFormFile.
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        assignmentId = assignmentId?.Trim();
        if (string.IsNullOrEmpty(assignmentId) || assignmentId.Length > MaxAssignmentIdLength || assignmentId.Contains('\0'))
        {
            ModelState.AddModelError("assignment_id", $"Required, at most {MaxAssignmentIdLength} characters.");
        }

        var scanLanguage = ApiNames.ParseLanguage(language);
        if (scanLanguage is null)
        {
            ModelState.AddModelError("language", "Must be 'python' or 'cpp'.");
        }

        if (templateCode?.Contains('\0') == true)
        {
            ModelState.AddModelError("template_code", "Must not contain the NUL character.");
        }

        if (file is null || file.Length == 0)
        {
            ModelState.AddModelError("file", "A .zip file is required.");
        }
        else if (!file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError("file", "Must be a .zip file.");
        }
        else if (file.Length > SubmissionArchiveReader.MaxArchiveBytes)
        {
            ModelState.AddModelError("file", $"Must be at most {SubmissionArchiveReader.MaxArchiveBytes / 1024 / 1024} MB.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        // Copied first so the zip reader, which reads synchronously, never touches the request body.
        using var archive = new MemoryStream((int)file!.Length);
        await file.CopyToAsync(archive, cancellationToken);
        archive.Position = 0;

        var result = SubmissionArchiveReader.Read(archive, scanLanguage!.Value);
        if (!result.IsValid)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("file", error);
            }

            return ValidationProblem(ModelState);
        }

        var scan = await intake.EnqueueAsync(ScanSource.Upload, assignmentId!, scanLanguage.Value, templateCode, result.Submissions);
        return Accepted(new ScanAcceptedResponse(scan.PublicId, "processing"));
    }

    [HttpGet("{scanId}")]
    [ProducesResponseType<WebScanDetail>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(string scanId, [FromQuery(Name = "pair_limit")] int? pairLimit,
        CancellationToken cancellationToken)
    {
        // A scan with n submissions has up to n(n-1)/2 pairs; the interface only needs the highest ones.
        var takePairs = Math.Clamp(pairLimit ?? DefaultPairLimit, 1, MaxPairLimit);
        var row = await Summaries(db.Scans.AsNoTracking().Where(x => x.PublicId == scanId))
            .SingleOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return NotFound();
        }

        var submissions = await db.Submissions.AsNoTracking()
            .Where(x => x.ScanId == row.Id)
            .Select(x => new { x.Id, x.ExternalId, x.StudentId, x.LineCount })
            .ToListAsync(cancellationToken);
        var externalIds = submissions.ToDictionary(x => x.Id, x => x.ExternalId);
        var pairs = await db.PairMatches.AsNoTracking()
            .Where(x => x.ScanId == row.Id)
            .OrderByDescending(x => x.Layer1Score).ThenBy(x => x.Id)
            .Take(takePairs)
            .Select(x => new { x.Id, x.SubmissionAId, x.SubmissionBId, x.Layer1Score, x.AiStatus, x.RiskLevel })
            .ToListAsync(cancellationToken);

        return Ok(new WebScanDetail(
            ToSummary(row),
            submissions
                .OrderBy(x => x.ExternalId, StringComparer.Ordinal)
                .Select(x => new WebSubmission(x.ExternalId, x.StudentId, x.LineCount))
                .ToList(),
            pairs
                .Select(x => new WebPair(x.Id, externalIds[x.SubmissionAId], externalIds[x.SubmissionBId], x.Layer1Score,
                    ApiNames.Of(x.AiStatus), x.RiskLevel is { } risk ? ApiNames.Of(risk) : null))
                .OrderByDescending(x => x.Similarity)
                .ThenBy(x => x.SubmissionAId, StringComparer.Ordinal)
                .ThenBy(x => x.SubmissionBId, StringComparer.Ordinal)
                .ToList()));
    }

    [HttpGet("{scanId}/pairs/{pairId:guid}")]
    [ProducesResponseType<WebPairDetail>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPair(string scanId, Guid pairId, CancellationToken cancellationToken)
    {
        var pair = await db.PairMatches.AsNoTracking()
            .Include(x => x.Scan)
            .Include(x => x.SubmissionA)
            .Include(x => x.SubmissionB)
            .SingleOrDefaultAsync(x => x.Id == pairId && x.Scan.PublicId == scanId, cancellationToken);
        if (pair is null)
        {
            return NotFound();
        }

        return Ok(new WebPairDetail(
            pair.Id,
            pair.Scan.PublicId,
            ApiNames.Of(pair.Scan.Language),
            pair.Layer1Score,
            ApiNames.Of(pair.AiStatus),
            pair.RiskLevel is { } risk ? ApiNames.Of(risk) : null,
            pair.AiExplanation,
            ToSource(pair.SubmissionA),
            ToSource(pair.SubmissionB),
            pair.Segments
                .OrderBy(x => x.AFrom).ThenBy(x => x.BFrom)
                .Select(x => new WebSegment(x.AFrom, x.ATo, x.BFrom, x.BTo))
                .ToList()));
    }

    private static IQueryable<ScanRow> Summaries(IQueryable<Scan> scans) => scans.Select(x => new ScanRow(
        x.Id, x.PublicId, x.AssignmentId, x.Language, x.Source, x.Status, x.ErrorMessage,
        x.Submissions.Count, x.PairMatches.Count, x.PairMatches.Max(p => (decimal?)p.Layer1Score),
        x.CreatedAt, x.StartedAt, x.FinishedAt));

    private static WebScanSummary ToSummary(ScanRow row) => new(
        row.PublicId, row.AssignmentId, ApiNames.Of(row.Language), ApiNames.Of(row.Source), ApiNames.Of(row.Status),
        row.ErrorMessage, row.SubmissionCount, row.PairCount, row.MaxSimilarity,
        row.CreatedAt, row.StartedAt, row.FinishedAt);

    private static WebSubmissionSource ToSource(Submission submission) =>
        new(submission.ExternalId, submission.StudentId, submission.LineCount, submission.SourceCode);

    private sealed record ScanRow(
        Guid Id, string PublicId, string? AssignmentId, ScanLanguage Language, ScanSource Source, ScanStatus Status,
        string? ErrorMessage, int SubmissionCount, int PairCount, decimal? MaxSimilarity,
        DateTimeOffset CreatedAt, DateTimeOffset? StartedAt, DateTimeOffset? FinishedAt);
}
