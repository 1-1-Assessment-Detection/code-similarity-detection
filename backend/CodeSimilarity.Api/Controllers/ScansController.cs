using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Dtos;
using CodeSimilarity.Api.Filters;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Controllers;

[ApiController]
[Route("api/v1/similarity/scans")]
// Hai bộ lọc chạy trước bước đọc body: thiếu khóa trả 401 trước; body sai (400) hoặc quá lớn (413) vẫn được ghi sổ.
// Bộ ghi sổ đứng ngoài cùng để thấy cả lượt 401 của khóa đã thu hồi
[AcceptIssuedApiKeys]
[ServiceFilter(typeof(ApiKeyFilter), Order = -3000)]
[ServiceFilter(typeof(ApiRequestLogFilter), Order = -3001)]
public class ScansController(AppDbContext db, ScanQueue queue, IConfiguration config) : ControllerBase
{
    private const long MaxRequestBytes = 20 * 1024 * 1024;

    // POST /api/v1/similarity/scans: tiếp nhận yêu cầu, lưu scan + bài nộp, trả 202
    [HttpPost]
    [EndpointSummary("Tạo lượt quét")]
    [EndpointDescription("Gửi các bài nộp để quét trùng lặp. Hệ thống xử lý nền, dùng scan_id trả về để lấy kết quả.")]
    [ProducesResponseType<ScanResponse>(StatusCodes.Status202Accepted, Description = "Đã tiếp nhận, đang xử lý")]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest, Description = "Dữ liệu sai hoặc trùng mã bài. Sửa theo nội dung message")]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status401Unauthorized, Description = "Thiếu hoặc sai khóa API")]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge, Description = "Yêu cầu vượt quá 20 MB")]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType, Description = "Sai kiểu nội dung, cần application/json")]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Description = "Lỗi phía máy chủ. Ghi lại thời điểm và scan_id trước khi gửi lại")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Create([FromBody] CreateScanRequest request, CancellationToken ct)
    {
        var error = Validate(request, out var language);
        if (error != null) return BadRequest(new ErrorResponse("bad_request", error));

        var now = DateTimeOffset.UtcNow;
        var scan = new Scan
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            PublicId = "scan_" + Guid.NewGuid().ToString("N")[..12],
            Source = ScanSource.Api,
            ApiKeyId = HttpContext.ApiKeyId(),
            AssignmentId = request.AssignmentId,
            Language = language,
            TemplateCode = request.TemplateCode,
            Status = Models.ScanStatus.Processing,
            Submissions = request.Submissions.Select(s => new Submission
            {
                Id = Guid.NewGuid(),
                CreatedAt = now,
                ExternalId = s.SubmissionId,
                StudentId = s.StudentId,
                SourceCode = s.SourceCode,
                LineCount = CountLines(s.SourceCode),
            }).ToList(),
        };

        db.Scans.Add(scan);
        await db.SaveChangesAsync(ct);
        HttpContext.Items[ApiRequestLogFilter.ScanIdItem] = scan.Id;
        queue.Enqueue(scan.Id);

        return Accepted(new ScanResponse(scan.PublicId, Dtos.ScanStatus.Processing));
    }

    // GET /api/v1/similarity/scans/{scanId}: trạng thái, và kết quả khi đã xong
    [HttpGet("{scanId}")]
    [EndpointSummary("Lấy kết quả")]
    [EndpointDescription("Gọi lại với khoảng chờ tăng dần cho tới khi status là done hoặc failed.")]
    [ProducesResponseType<ScanResponse>(StatusCodes.Status200OK, Description = "Trạng thái lượt quét, kèm kết quả khi đã xong")]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status401Unauthorized, Description = "Thiếu hoặc sai khóa API")]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status404NotFound, Description = "Không tìm thấy lượt quét")]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Description = "Lỗi phía máy chủ. Ghi lại thời điểm và scan_id trước khi gửi lại")]
    public async Task<IActionResult> Get([Description("Mã lượt quét nhận được khi tạo")] string scanId, CancellationToken ct)
    {
        var scan = await db.Scans.AsNoTracking().FirstOrDefaultAsync(s => s.PublicId == scanId && s.Source == ScanSource.Api, ct);
        if (scan == null) return NotFound(new ErrorResponse("not_found", $"Không tìm thấy scan_id '{scanId}'."));

        if (scan.Status != Models.ScanStatus.Done)
        {
            var status = scan.Status == Models.ScanStatus.Failed ? Dtos.ScanStatus.Failed : Dtos.ScanStatus.Processing;
            return Ok(new ScanResponse(scan.PublicId, status));
        }

        var submissions = await db.Submissions.AsNoTracking().Where(s => s.ScanId == scan.Id).ToListAsync(ct);
        var pairs = await db.PairMatches.AsNoTracking().Where(p => p.ScanId == scan.Id).ToListAsync(ct);
        // Tạm trả link dạng ví dụ của hợp đồng; khi có trang báo cáo thật thì đổi ReportBaseUrl trong cấu hình
        var baseUrl = $"{config["ReportBaseUrl"] ?? "https://example.com/reports"}/{scan.PublicId}";

        // Mỗi bài nộp lấy cặp có độ giống cao nhất
        var results = new List<ScanResultDto>();
        foreach (var sub in submissions)
        {
            var best = pairs
                .Where(p => p.SubmissionAId == sub.Id || p.SubmissionBId == sub.Id)
                .OrderByDescending(p => p.Layer1Score)
                .FirstOrDefault();
            // Mã bài do bên gửi đặt, có thể chứa "/" hay "#"
            var reportUrl = $"{baseUrl}/{Uri.EscapeDataString(sub.ExternalId)}";
            if (best == null)
            {
                // Bài không trùng với bài nào vẫn có trong kết quả để nhóm 1.2 đối chiếu đủ danh sách
                results.Add(new ScanResultDto(sub.ExternalId, sub.StudentId, 0, null, [], "Không phát hiện đoạn trùng với bài nào khác.", Dtos.RiskLevel.Low, reportUrl));
                continue;
            }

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
                reportUrl));
        }

        return Ok(new ScanResponse(scan.PublicId, Dtos.ScanStatus.Done, results, ReadAiUsage(scan.PipelineConfig)));
    }

    // Mức dùng AI do ScanWorker lưu trong pipeline_config; scan cũ không có thì trả null
    private static AiUsageSummary? ReadAiUsage(string? pipelineConfig)
    {
        if (pipelineConfig == null) return null;
        try { return JsonSerializer.Deserialize<ConfigJson>(pipelineConfig)?.AiUsage; }
        catch (JsonException) { return null; }
    }

    private record ConfigJson([property: JsonPropertyName("ai_usage")] AiUsageSummary? AiUsage);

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

    // Segments (jsonb) do AnalysisController lưu: {"a":[{start_line,..}],"b":[...]}, a/b theo thứ tự A/B của cặp trong DB.
    // AI đã chấm thì lấy các dòng AI chỉ ra (ai_a, ai_b); chưa có thì đổi tọa độ Lớp 1 thành khoảng dòng: đoạn kết thúc ở cột 0 thì dòng cuối là dòng trước đó.
    private static List<LineRangeDto> ReadLines(string segmentsJson, bool isA)
    {
        SegmentsJson? segments;
        try { segments = JsonSerializer.Deserialize<SegmentsJson>(segmentsJson); }
        catch (JsonException) { segments = null; }

        if ((isA ? segments?.AiA : segments?.AiB) is { } aiLines) return aiLines;
        return (isA ? segments?.A : segments?.B)?
            .Select(s => new LineRangeDto(s.StartLine, s.EndColumn == 0 && s.EndLine > s.StartLine ? s.EndLine - 1 : s.EndLine))
            .ToList() ?? [];
    }

    private record SegmentsJson(
        [property: JsonPropertyName("a")] List<SpanDto> A,
        [property: JsonPropertyName("b")] List<SpanDto> B,
        [property: JsonPropertyName("ai_a")] List<LineRangeDto>? AiA = null,
        [property: JsonPropertyName("ai_b")] List<LineRangeDto>? AiB = null);
}
