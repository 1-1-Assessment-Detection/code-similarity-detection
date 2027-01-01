using System.Text.Json;
using System.Text.Json.Serialization;
using CodeSimilarity.AIHarness;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Dtos;
using CodeSimilarity.Api.Filters;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services;
using CodeSimilarity.Api.Services.Auth;
using CodeSimilarity.Matching;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CodeSimilarity.Api.Controllers;

/// <summary>
/// Quét trùng từ file zip, lưu phiên quét vào DB. Đăng nhập không bắt buộc: có đăng nhập thì lượt quét thuộc về
/// người đó và hiện trong lịch sử; không thì chỉ mở được bằng scan_id.
/// </summary>
[ApiController]
[Route("api/v1/similarity/analyze")]
[ServiceFilter(typeof(ApiKeyFilter))]
public class AnalysisController(AppDbContext db, ILogger<AnalysisController> logger,
    IOptions<PairSelectionOptions> pairSelection, ScanQueue queue, AiTemplateDetector? ai = null,
    R2Storage? storage = null) : ControllerBase
{
    private const double DefaultMinSimilarity = 30;
    private const long MaxZipBytes = 20 * 1024 * 1024;

    // POST: nhận zip (field "file"), chạy luồng, lưu DB, trả kết quả thuật toán ngay; AI chấm các cặp vùng xám ở nền
    [HttpPost]
    [RequestSizeLimit(MaxZipBytes)]
    [UploadSizeFilter]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Create(IFormFile? file, [FromForm(Name = "min_similarity")] double? minSimilarity, CancellationToken ct)
    {
        if (file == null || file.Length == 0) return BadRequest(new ErrorResponse("bad_request", "Thiếu file zip (field 'file')."));
        var min = minSimilarity ?? DefaultMinSimilarity;
        if (min is < 0 or > 100) return BadRequest(new ErrorResponse("bad_request", "min_similarity phải từ 0 đến 100."));

        // Đọc zip vào bộ nhớ để ZipArchive đọc được (stream upload không seek được)
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        buffer.Position = 0;
        var (zip, error) = ZipReader.Read(buffer);
        if (zip == null) return BadRequest(new ErrorResponse("bad_request", error!));

        var now = DateTimeOffset.UtcNow;
        var scan = new Scan
        {
            Id = Guid.NewGuid(),
            UserId = User.UserId(),
            PublicId = "scan_" + Guid.NewGuid().ToString("N")[..12],
            Source = ScanSource.Upload,
            Language = zip.Language == "python" ? ScanLanguage.Python : ScanLanguage.Cpp,
            TemplateCode = zip.TemplateCode,
            AssignmentId = Path.GetFileNameWithoutExtension(file.FileName),
            Status = Models.ScanStatus.Processing,
            CreatedAt = now,
            StartedAt = now,
        };

        using var aiMeter = AiUsageMeter.Start();
        PipelineOutput output;
        try
        {
            output = await AnalysisPipeline.RunAsync(zip.Submissions, zip.TemplateCode, zip.Language, ai, pairSelection.Value, ScanSource.Upload, ct);
            logger.LogInformation("Vùng xám: {Count} cặp cần AI xem lại", output.AiCandidates.Count);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Quét zip thất bại");
            scan.Status = Models.ScanStatus.Failed;
            scan.ErrorMessage = ex.Message;
            scan.FinishedAt = DateTimeOffset.UtcNow;
            db.Scans.Add(scan);
            await db.SaveChangesAsync(ct);
            return StatusCode(500, new ErrorResponse("internal_error", "Xử lý bài nộp thất bại."));
        }

        // Lưu tất cả bài và tất cả cặp có điểm > 0 trong một lần ghi (một transaction)
        var skippedNames = output.Skipped.Select(s => s.Name).ToHashSet();
        var subs = zip.Submissions.ToDictionary(f => f.Name, f => new Submission
        {
            Id = Guid.NewGuid(),
            ScanId = scan.Id,
            ExternalId = f.Name,
            StudentId = f.Name,
            SourceCode = f.Code,
            LineCount = f.Code.Split('\n').Length,
            ParseFailed = skippedNames.Contains(f.Name),
            CreatedAt = now,
        });
        scan.Submissions = subs.Values.ToList();
        var aiPairs = output.AiCandidates.Select(c => (c.NameA, c.NameB)).ToHashSet();
        scan.PairMatches = output.Pairs.Select(p =>
        {
            var match = ToPairMatch(scan.Id, subs, p, now);
            if (aiPairs.Contains((p.NameA, p.NameB))) match.AiStatus = AiStatus.Pending;
            return match;
        }).ToList();
        scan.PipelineConfig = JsonSerializer.Serialize(new ConfigJson(
            AnalysisPipeline.K, AnalysisPipeline.W, zip.TemplateName,
            output.IdenticalGroups.Select(g => new IdenticalGroupDto(g.Kind.ToString().ToLowerInvariant(), g.SubmissionIds)).ToList(),
            output.Skipped.Select(s => new SkippedDto(s.Name, s.Reason)).ToList(),
            output.Warnings,
            output.AiTemplateRegions.ToDictionary(r => r.Key, r => r.Value.Select(ToDto).ToList()),
            aiMeter.Summary));
        scan.Status = Models.ScanStatus.Done;
        scan.FinishedAt = DateTimeOffset.UtcNow;

        db.Scans.Add(scan);
        await db.SaveChangesAsync(ct);
        if (aiPairs.Count > 0) queue.Enqueue(scan.Id);
        await StoreZipAsync(scan.PublicId, buffer);

        return Ok(BuildResponse(scan, scan.Submissions, scan.PairMatches, min));
    }

    private static string ZipKey(string scanId) => $"scans/{scanId}.zip";

    // Lưu file zip gốc lên R2 với tên scans/{scan_id}.zip. Đây chỉ là bản lưu thêm (bài đã nằm trong DB),
    // nên lỗi thì ghi log chứ không làm hỏng lượt quét.
    private async Task StoreZipAsync(string scanId, MemoryStream zip)
    {
        if (storage == null) return;
        try
        {
            if (await storage.WouldExceedLimitAsync(zip.Length, CancellationToken.None))
            {
                logger.LogWarning("Kho R2 đã chạm mức giới hạn: không lưu file zip của {ScanId}", scanId);
                return;
            }
            zip.Position = 0;
            // Kết quả đã lưu DB rồi: người dùng đóng trang giữa chừng thì vẫn lưu nốt file
            await storage.UploadAsync(ZipKey(scanId), zip, "application/zip", CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Không lưu được file zip của {ScanId} lên R2", scanId);
        }
    }

    // GET /{scanId}: mở lại một phiên đã quét, kể cả lượt quét của Nhóm 1.2 (nút "Xem báo cáo đầy đủ")
    [HttpGet("{scanId}")]
    public async Task<IActionResult> Get(string scanId, [FromQuery(Name = "min_similarity")] double? minSimilarity, CancellationToken ct)
    {
        var scan = await VisibleScans()
            .FirstOrDefaultAsync(s => s.PublicId == scanId, ct);
        if (scan == null) return NotFound(new ErrorResponse("not_found", $"Không tìm thấy scan_id '{scanId}'."));

        // Không tải source_code về, response không cần
        var subs = await db.Submissions.AsNoTracking().Where(s => s.ScanId == scan.Id)
            .Select(s => new Submission { Id = s.Id, ExternalId = s.ExternalId }).ToListAsync(ct);
        var pairs = await db.PairMatches.AsNoTracking().Where(p => p.ScanId == scan.Id).ToListAsync(ct);

        // Câu trả lời nguyên văn của lần thử cuối cho từng cặp
        var attempts = await db.AiAttempts.AsNoTracking()
            .Where(x => x.PairMatch!.ScanId == scan.Id && x.RawResponse != null)
            .Select(x => new { x.PairMatchId, x.AttemptNo, x.RawResponse }).ToListAsync(ct);
        var rawOutputs = attempts.GroupBy(x => x.PairMatchId)
            .ToDictionary(g => g.Key, g => g.MaxBy(x => x.AttemptNo)!.RawResponse!);

        return Ok(BuildResponse(scan, subs, pairs, minSimilarity ?? DefaultMinSimilarity, rawOutputs));
    }

    // GET /{scanId}/compare?a=...&b=...: code gốc của hai bài cùng tọa độ các đoạn nghi trùng để FE tô màu
    [HttpGet("{scanId}/compare")]
    public async Task<IActionResult> Compare(string scanId, [FromQuery] string a, [FromQuery] string b, CancellationToken ct)
    {
        var scan = await VisibleScans()
            .FirstOrDefaultAsync(s => s.PublicId == scanId, ct);
        if (scan == null) return NotFound(new ErrorResponse("not_found", $"Không tìm thấy scan_id '{scanId}'."));

        var files = await db.Submissions.AsNoTracking()
            .Where(s => s.ScanId == scan.Id && (s.ExternalId == a || s.ExternalId == b))
            .Select(s => new { s.Id, s.ExternalId, s.SourceCode }).ToListAsync(ct);
        var fa = files.FirstOrDefault(f => f.ExternalId == a);
        var fb = files.FirstOrDefault(f => f.ExternalId == b);
        if (fa == null || fb == null) return NotFound(new ErrorResponse("not_found", "Không tìm thấy bài nộp trong phiên quét."));

        var pair = await db.PairMatches.AsNoTracking().FirstOrDefaultAsync(p => p.ScanId == scan.Id
            && ((p.SubmissionAId == fa.Id && p.SubmissionBId == fb.Id) || (p.SubmissionAId == fb.Id && p.SubmissionBId == fa.Id)), ct);
        if (pair == null) return NotFound(new ErrorResponse("not_found", "Hai bài này không có điểm chung nào."));

        // Hiển thị code đã bỏ template và comment (cùng số dòng/cột với tọa độ)
        var language = scan.Language == ScanLanguage.Python ? "python" : "cpp";
        var aiRegions = scan.PipelineConfig == null ? null : ReadConfig(scan.PipelineConfig)?.AiTemplateRegions;
        string Display(string name, string code) => AnalysisPipeline.CleanForDisplay(code, scan.TemplateCode, language,
            aiRegions != null && aiRegions.TryGetValue(name, out var spans)
                ? spans.Select(ToSpan) : null);

        // Segments lưu theo thứ tự A/B của cặp trong DB, đổi lại theo thứ tự người dùng yêu cầu
        var seg = ReadSegments(pair.Segments);
        var same = pair.SubmissionAId == fa.Id;
        return Ok(new CompareResponse((double)pair.Layer1Score,
            same ? seg.AInB : seg.BInA, same ? seg.BInA : seg.AInB,
            new CompareFileDto(fa.ExternalId, Display(fa.ExternalId, fa.SourceCode), same ? seg.A : seg.B, same ? seg.AiA : seg.AiB),
            new CompareFileDto(fb.ExternalId, Display(fb.ExternalId, fb.SourceCode), same ? seg.B : seg.A, same ? seg.AiB : seg.AiA)));
    }

    // GET /{scanId}/zip: tải lại file zip gốc. Lượt quét của Nhóm 1.2 và lượt quét mà R2 không lưu được thì không có file.
    [HttpGet("{scanId}/zip")]
    public async Task<IActionResult> DownloadZip(string scanId, CancellationToken ct)
    {
        var scan = await VisibleScans()
            .Where(s => s.PublicId == scanId)
            .Select(s => new { s.PublicId, s.AssignmentId }).FirstOrDefaultAsync(ct);
        if (scan == null) return NotFound(new ErrorResponse("not_found", $"Không tìm thấy scan_id '{scanId}'."));

        (Stream Content, long Length)? zip;
        try
        {
            zip = storage == null ? null : await storage.OpenReadAsync(ZipKey(scan.PublicId), ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Không đọc được file zip của {ScanId} từ R2", scan.PublicId);
            return StatusCode(503, new ErrorResponse("service_unavailable", "Kho lưu tệp đang gặp lỗi. Vui lòng thử lại sau."));
        }
        if (zip is not { } file) return NotFound(new ErrorResponse("not_found", "Lượt quét này không có tệp ZIP để tải lại."));

        // Có độ dài thì trình duyệt mới biết file bị đứt giữa chừng, thay vì lưu một file zip hỏng
        Response.ContentLength = file.Length;
        Response.Headers.CacheControl = "no-store";
        return File(file.Content, "application/zip", $"{scan.AssignmentId ?? scan.PublicId}.zip");
    }

    // GET: lịch sử quét của người đang đăng nhập, mới nhất trước
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery(Name = "page_size")] int pageSize = 20, CancellationToken ct = default)
    {
        if (User.UserId() is not { } userId)
            return Unauthorized(new ErrorResponse("unauthorized", "Đăng nhập để xem lịch sử quét."));

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Scans.AsNoTracking().Where(s => s.Source == ScanSource.Upload && s.UserId == userId);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(s => new { s.PublicId, s.AssignmentId, s.Status, s.Language, s.CreatedAt, Count = s.Submissions.Count })
            .ToListAsync(ct);

        var items = rows.Select(r => new AnalysisListItemDto(
            r.PublicId, r.AssignmentId, r.Status.ToString().ToLowerInvariant(), r.Language.ToString().ToLowerInvariant(), r.CreatedAt, r.Count)).ToList();
        return Ok(new AnalysisListResponse(page, pageSize, total, items));
    }

    // Lượt quét của người khác coi như không tồn tại
    private IQueryable<Scan> VisibleScans()
    {
        var userId = User.UserId();
        return db.Scans.AsNoTracking().Where(s => s.UserId == null || s.UserId == userId);
    }

    private static AnalysisResponse BuildResponse(Scan scan, List<Submission> subs, List<PairMatch> pairs, double min,
        Dictionary<Guid, string>? rawOutputs = null)
    {
        var names = subs.ToDictionary(s => s.Id, s => s.ExternalId);
        var config = scan.PipelineConfig == null ? null : ReadConfig(scan.PipelineConfig);

        var items = pairs
            .Where(p => (double)p.Layer1Score >= min)
            .OrderByDescending(p => p.Layer1Score)
            .Select(p =>
            {
                var seg = ReadSegments(p.Segments);
                return new AnalysisPairDto(names[p.SubmissionAId], names[p.SubmissionBId], (double)p.Layer1Score,
                    seg.AInB, seg.BInA, seg.A, seg.B,
                    p.AiStatus.ToString().ToLowerInvariant(), p.RiskLevel?.ToString().ToLowerInvariant(), p.AiScore,
                    // Trả nguyên văn câu trả lời của AI; không có log (bản giả lập) thì dùng phần giải thích đã lưu
                    p.AiStatus == AiStatus.Done ? rawOutputs?.GetValueOrDefault(p.Id) ?? p.AiExplanation : p.AiExplanation);
            }).ToList();

        return new AnalysisResponse(
            scan.PublicId, scan.AssignmentId, scan.Status.ToString().ToLowerInvariant(), scan.Language.ToString().ToLowerInvariant(),
            scan.CreatedAt, subs.Count, min, items,
            config?.IdenticalGroups ?? [], config?.Skipped ?? [], config?.Warnings ?? [],
            pairs.Count(p => p.AiStatus == AiStatus.Pending), config?.AiUsage);
    }

    // DB bắt buộc submission_a < submission_b (CK_pair_matches_submission_order), nên đổi chỗ A/B nếu cần.
    // So sánh theo chuỗi hex vì thứ tự uuid của PostgreSQL khác Guid.CompareTo của .NET.
    internal static PairMatch ToPairMatch(Guid scanId, Dictionary<string, Submission> subs, PairOutcome p, DateTimeOffset now)
    {
        var a = subs[p.NameA];
        var b = subs[p.NameB];
        var r = p.Result;
        var swap = string.CompareOrdinal(a.Id.ToString(), b.Id.ToString()) > 0;
        if (swap)
        {
            (a, b) = (b, a);
        }

        var segments = swap
            ? new SegmentsJson(Math.Round(r.ContainmentB * 100, 2), Math.Round(r.ContainmentA * 100, 2),
                r.SpansB.Select(ToDto).ToList(), r.SpansA.Select(ToDto).ToList())
            : new SegmentsJson(Math.Round(r.ContainmentA * 100, 2), Math.Round(r.ContainmentB * 100, 2),
                r.SpansA.Select(ToDto).ToList(), r.SpansB.Select(ToDto).ToList());

        return new PairMatch
        {
            Id = Guid.NewGuid(),
            ScanId = scanId,
            SubmissionAId = a.Id,
            SubmissionBId = b.Id,
            Layer1Score = (decimal)Math.Round(r.Jaccard * 100, 2),
            Segments = JsonSerializer.Serialize(segments),
            AiStatus = AiStatus.Skipped,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    // Dựng lại yêu cầu chấm cặp từ dữ liệu đã lưu, để chạy nền được cả sau khi khởi động lại.
    // classSubmissions (code gốc cả lớp) bắt buộc: thiếu thì AI mất công cụ đếm tần suất và hay báo nhầm bài tự làm.
    internal static PairCheckRequest ToCheckRequest(Scan scan, PairMatch match, Submission a, Submission b,
        IReadOnlyList<SessionSubmission> classSubmissions)
    {
        var language = scan.Language == ScanLanguage.Python ? "python" : "cpp";
        var aiRegions = scan.PipelineConfig == null ? null : ReadConfig(scan.PipelineConfig)?.AiTemplateRegions;
        string Cleaned(Submission s) => AnalysisPipeline.CleanForDisplay(s.SourceCode, scan.TemplateCode, language,
            aiRegions != null && aiRegions.TryGetValue(s.ExternalId, out var spans) ? spans.Select(ToSpan) : null);

        var seg = ReadSegments(match.Segments);
        return new PairCheckRequest(a.ExternalId, b.ExternalId, Cleaned(a), Cleaned(b), (double)match.Layer1Score,
            AnalysisPipeline.ToLineRanges(seg.A.Select(ToSpan)), AnalysisPipeline.ToLineRanges(seg.B.Select(ToSpan)),
            scan.TemplateCode, language, classSubmissions);
    }

    // Lưu các dòng AI chỉ ra cạnh tọa độ Lớp 1; a, b theo thứ tự A/B của cặp trong DB
    internal static void SetAiLines(PairMatch match, IEnumerable<LineRange> a, IEnumerable<LineRange> b)
    {
        static List<LineRangeDto> Lines(IEnumerable<LineRange> lines) => lines.Select(r => new LineRangeDto(r.FromLine, r.ToLine)).ToList();
        match.Segments = JsonSerializer.Serialize(ReadSegments(match.Segments) with { AiA = Lines(a), AiB = Lines(b) });
    }

    // Phiên quét cũ có thể lưu theo định dạng khác: đọc không được thì coi như không có tọa độ, không để API lỗi 500
    private static SegmentsJson ReadSegments(string json)
    {
        try { return JsonSerializer.Deserialize<SegmentsJson>(json) ?? new SegmentsJson(0, 0, [], []); }
        catch (JsonException) { return new SegmentsJson(0, 0, [], []); }
    }

    private static ConfigJson? ReadConfig(string json)
    {
        try { return JsonSerializer.Deserialize<ConfigJson>(json); }
        catch (JsonException) { return null; }
    }

    private static SpanDto ToDto(CodeSpan s) => new(s.StartLine, s.StartColumn, s.EndLine, s.EndColumn);

    private static CodeSpan ToSpan(SpanDto s) => new(s.StartLine, s.StartColumn, s.EndLine, s.EndColumn);

    // Định dạng lưu trong cột jsonb. ai_a, ai_b chỉ có khi AI đã chấm xong cặp
    private record SegmentsJson(
        [property: JsonPropertyName("a_in_b")] double AInB,
        [property: JsonPropertyName("b_in_a")] double BInA,
        [property: JsonPropertyName("a")] List<SpanDto> A,
        [property: JsonPropertyName("b")] List<SpanDto> B,
        [property: JsonPropertyName("ai_a"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<LineRangeDto>? AiA = null,
        [property: JsonPropertyName("ai_b"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<LineRangeDto>? AiB = null);

    private record ConfigJson(
        [property: JsonPropertyName("k")] int K,
        [property: JsonPropertyName("w")] int W,
        [property: JsonPropertyName("template_file")] string? TemplateFile,
        [property: JsonPropertyName("identical_groups")] List<IdenticalGroupDto> IdenticalGroups,
        [property: JsonPropertyName("skipped")] List<SkippedDto> Skipped,
        [property: JsonPropertyName("warnings")] List<string> Warnings,
        [property: JsonPropertyName("ai_template_regions")] Dictionary<string, List<SpanDto>>? AiTemplateRegions = null,
        [property: JsonPropertyName("ai_usage")] AiUsageSummary? AiUsage = null);
}
