using System.Text.Json;
using System.Text.Json.Serialization;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Dtos;
using CodeSimilarity.Api.Filters;
using CodeSimilarity.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Controllers;

[ApiController]
[Route("api/v1/similarity/scans")]
[ServiceFilter(typeof(ApiKeyFilter))]
public class ScansController(AppDbContext db) : ControllerBase
{
    // POST /api/v1/similarity/scans: tiếp nhận yêu cầu, lưu scan + bài nộp, trả 202
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateScanRequest request, CancellationToken ct)
    {
        var error = Validate(request, out var language);
        if (error != null) return BadRequest(new ErrorResponse("bad_request", error));

        var scan = new Scan
        {
            PublicId = "scan_" + Guid.NewGuid().ToString("N")[..12],
            Source = ScanSource.Api,
            AssignmentId = request.AssignmentId,
            Language = language,
            TemplateCode = request.TemplateCode,
            Status = Models.ScanStatus.Processing,
            Submissions = request.Submissions.Select(s => new Submission
            {
                ExternalId = s.SubmissionId,
                StudentId = s.StudentId,
                SourceCode = s.SourceCode,
                LineCount = CountLines(s.SourceCode),
            }).ToList(),
        };

        db.Scans.Add(scan);
        await db.SaveChangesAsync(ct);

        return Accepted(new ScanResponse(scan.PublicId, Dtos.ScanStatus.Processing));
    }

    // GET /api/v1/similarity/scans/{scanId}: trạng thái, và kết quả khi đã xong
    [HttpGet("{scanId}")]
    public async Task<IActionResult> Get(string scanId, CancellationToken ct)
    {
        var scan = await db.Scans.AsNoTracking().FirstOrDefaultAsync(s => s.PublicId == scanId && s.Source == ScanSource.Api, ct);
        if (scan == null) return NotFound(new ErrorResponse("not_found", $"Không tìm thấy scan_id '{scanId}'."));

        if (scan.Status != Models.ScanStatus.Done)
        {
            var status = scan.Status == Models.ScanStatus.Failed ? "failed" : Dtos.ScanStatus.Processing;
            return Ok(new ScanResponse(scan.PublicId, status));
        }

        var submissions = await db.Submissions.AsNoTracking().Where(s => s.ScanId == scan.Id).ToListAsync(ct);
        var pairs = await db.PairMatches.AsNoTracking().Where(p => p.ScanId == scan.Id).ToListAsync(ct);
        var baseUrl = $"{Request.Scheme}://{Request.Host}/reports/{scan.PublicId}";

        // Mỗi bài nộp lấy cặp có độ giống cao nhất
        var results = new List<ScanResultDto>();
        foreach (var sub in submissions)
        {
            var best = pairs
                .Where(p => p.SubmissionAId == sub.Id || p.SubmissionBId == sub.Id)
                .OrderByDescending(p => p.Layer1Score)
                .FirstOrDefault();
            if (best == null) continue;

            var isA = best.SubmissionAId == sub.Id;
            var other = submissions.First(s => s.Id == (isA ? best.SubmissionBId : best.SubmissionAId));

            results.Add(new ScanResultDto(
                sub.ExternalId,
                sub.StudentId,
                (double)best.Layer1Score,
                other.ExternalId,
                ReadLines(best.Segments, isA),
                best.AiExplanation ?? "",
                (best.RiskLevel ?? Models.RiskLevel.Low).ToString().ToLowerInvariant(),
                $"{baseUrl}/{sub.ExternalId}"));
        }

        return Ok(new ScanResponse(scan.PublicId, Dtos.ScanStatus.Done, results));
    }

    private static string? Validate(CreateScanRequest r, out ScanLanguage language)
    {
        language = default;
        if (string.IsNullOrWhiteSpace(r.AssignmentId)) return "assignment_id là bắt buộc.";
        if (r.Submissions == null || r.Submissions.Count == 0) return "submissions không được rỗng.";

        if (string.IsNullOrWhiteSpace(r.Language)
            || !Enum.GetNames<ScanLanguage>().Contains(r.Language, StringComparer.OrdinalIgnoreCase))
            return "language chỉ hỗ trợ: python, cpp.";
        language = Enum.Parse<ScanLanguage>(r.Language, ignoreCase: true);

        foreach (var s in r.Submissions)
        {
            if (s == null || string.IsNullOrWhiteSpace(s.SubmissionId)
                || string.IsNullOrWhiteSpace(s.StudentId) || string.IsNullOrWhiteSpace(s.SourceCode))
                return "Mỗi bài nộp cần submission_id, student_id và source_code.";
        }
        if (r.Submissions.Select(s => s.SubmissionId).Distinct().Count() != r.Submissions.Count)
            return "submission_id bị trùng trong cùng một request.";

        return null;
    }

    private static int CountLines(string code) => code.Split('\n').Length;

    // Giả định định dạng segments (jsonb): [{"a":{"from_line":3,"to_line":4},"b":{"from_line":3,"to_line":4}}]
    // "a"/"b" là đoạn trùng trong submission_a/submission_b của cặp.
    private static List<LineRangeDto> ReadLines(string segmentsJson, bool isA)
    {
        var segments = JsonSerializer.Deserialize<List<SegmentJson>>(segmentsJson) ?? [];
        return segments
            .Select(s => isA ? s.A : s.B)
            .Where(r => r != null)
            .Select(r => new LineRangeDto(r!.FromLine, r.ToLine))
            .ToList();
    }

    private record SegmentJson(
        [property: JsonPropertyName("a")] LineJson? A,
        [property: JsonPropertyName("b")] LineJson? B);

    private record LineJson(
        [property: JsonPropertyName("from_line")] int FromLine,
        [property: JsonPropertyName("to_line")] int ToLine);
}
