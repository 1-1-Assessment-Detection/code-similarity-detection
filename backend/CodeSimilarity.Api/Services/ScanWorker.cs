using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using CodeSimilarity.AIHarness;
using CodeSimilarity.AIHarness.Models;
using CodeSimilarity.Api.Controllers;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CodeSimilarity.Api.Services;

/// <summary>Hàng đợi các scan đang chờ xử lý nền.</summary>
public class ScanQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();
    public void Enqueue(Guid scanId) => _channel.Writer.TryWrite(scanId);
    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}

/// <summary>
/// Chạy nền: lấy scan từ hàng đợi, chạy luồng so khớp, nhờ AI xem các cặp vùng xám, lưu kết quả và đổi trạng thái sang done.
/// Khi khởi động lại, các scan còn dở (processing) được đưa vào hàng đợi chạy lại.
/// Phiên upload ZIP đã so khớp xong trong request, ở đây chỉ còn phần AI chấm các cặp đang chờ.
/// </summary>
public class ScanWorker(IServiceScopeFactory scopes, ScanQueue queue, ILogger<ScanWorker> logger) : BackgroundService
{
    // Mức nghi vấn theo điểm Lớp 1 (xem "Mức nghi vấn đạo code"): từ 50% là cần xem, từ 70% là cao
    public const double MediumFrom = 50;
    public const double HighFrom = 70;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await RequeueUnfinishedAsync(ct);
        await foreach (var scanId in queue.ReadAllAsync(ct))
        {
            // Đo toàn bộ lời gọi AI của lượt chạy này; đặt ở đây để lượt quét lỗi vẫn biết đã tốn bao nhiêu token
            using var aiMeter = AiUsageMeter.Start();
            try { await ProcessAsync(scanId, aiMeter, ct); }
            // Một scan lỗi (kể cả hết giờ) không được làm dừng worker; chỉ dừng khi host đang tắt
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogError(ex, "Xử lý scan {ScanId} thất bại", scanId);
                await MarkFailedAsync(scanId, ex.Message, aiMeter.Summary);
            }
        }
    }

    private async Task RequeueUnfinishedAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ids = await db.Scans.Where(s => (s.Source == ScanSource.Api
                    && (s.Status == Models.ScanStatus.Processing || s.Status == Models.ScanStatus.Queued))
                || (s.Source == ScanSource.Upload && s.PairMatches.Any(p => p.AiStatus == AiStatus.Pending)))
                .Select(s => s.Id).ToListAsync(ct);
            foreach (var id in ids) queue.Enqueue(id);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning("Không nạp lại được các scan dở dang: {Message}", ex.Message);
        }
    }

    private async Task ProcessAsync(Guid scanId, AiUsageMeter aiMeter, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();

        var scan = await db.Scans.Include(s => s.Submissions).FirstOrDefaultAsync(s => s.Id == scanId, ct);
        if (scan == null || (scan.Source != ScanSource.Upload && scan.Status == Models.ScanStatus.Done)) return;

        var watch = Stopwatch.StartNew();
        logger.LogInformation("Bắt đầu lượt quét {PublicId} ({ScanId}, {Source}): {Submissions} bài",
            scan.PublicId, scan.Id, scan.Source, scan.Submissions.Count);
        if (scan.Source == ScanSource.Upload)
        {
            await CheckPendingPairsAsync(sp, db, scan, aiMeter, watch, ct);
            return;
        }

        scan.StartedAt = DateTimeOffset.UtcNow;
        var language = scan.Language == ScanLanguage.Python ? "python" : "cpp";
        var files = scan.Submissions.Select(s => new InputFile(s.ExternalId, s.SourceCode)).ToList();

        var output = await AnalysisPipeline.RunAsync(files, scan.TemplateCode, language,
            sp.GetService<AiTemplateDetector>(), sp.GetRequiredService<IOptions<PairSelectionOptions>>().Value, scan.Source, ct);

        var now = DateTimeOffset.UtcNow;
        var subs = scan.Submissions.ToDictionary(s => s.ExternalId);
        foreach (var name in output.Skipped.Select(s => s.Name)) subs[name].ParseFailed = true;

        // Chạy lại sau khi bị ngắt giữa chừng thì làm lại từ đầu
        db.PairMatches.RemoveRange(await db.PairMatches.Where(p => p.ScanId == scan.Id).ToListAsync(ct));
        var pairs = output.Pairs.Select(p => (Pair: p, Match: AnalysisController.ToPairMatch(scan.Id, subs, p, now))).ToList();
        foreach (var (p, match) in pairs)
        {
            var score = (double)match.Layer1Score;
            match.RiskLevel = RiskFromScore(score);
            match.AiExplanation = $"Hai bài giống nhau {score:F1}% theo so khớp mã nguồn (đã bỏ template và comment).";
        }

        // Cặp vùng xám: nhờ AI xem lại, AI lỗi thì giữ kết quả theo điểm
        var toCheck = output.AiCandidates.Select(request =>
        {
            var match = pairs.First(x => (x.Pair.NameA == request.NameA && x.Pair.NameB == request.NameB)).Match;
            // DB có thể đảo A/B của cặp: hỏi AI theo đúng thứ tự trong DB để câu trả lời khớp với cặp đã lưu
            var ordered = subs[request.NameA].Id == match.SubmissionAId ? request : request with
            {
                NameA = request.NameB, NameB = request.NameA, CodeA = request.CodeB, CodeB = request.CodeA,
                SegmentsA = request.SegmentsB, SegmentsB = request.SegmentsA,
            };
            return (Request: ordered, Match: match);
        }).ToList();
        await foreach (var _ in CheckPairsAsync(sp, db, scan, toCheck, ct)) { }
        db.PairMatches.AddRange(pairs.Select(x => x.Match));

        scan.PipelineConfig = JsonSerializer.Serialize(new
        {
            k = AnalysisPipeline.K, w = AnalysisPipeline.W,
            skipped = output.Skipped, warnings = output.Warnings,
            ai_usage = TotalAiUsage(scan.PipelineConfig, aiMeter.Summary),
        });
        scan.Status = Models.ScanStatus.Done;
        scan.FinishedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        LogFinished(scan, toCheck.Select(p => p.Match), aiMeter.Summary, watch);
    }

    private void LogFinished(Scan scan, IEnumerable<PairMatch> checkedPairs, AiUsageSummary usage, Stopwatch watch)
    {
        var done = checkedPairs.ToLookup(p => p.AiStatus == AiStatus.Done);
        logger.LogInformation("Xong lượt quét {PublicId}: {Seconds} giây, AI chấm được {Done} cặp, lỗi {Failed} cặp, {Calls} lượt gọi AI, {Tokens} token",
            scan.PublicId, (int)watch.Elapsed.TotalSeconds, done[true].Count(), done[false].Count(), usage.RequestCount, usage.TotalTokens);
    }

    // Lưu sau từng cặp để giao diện thấy kết quả dần, và khởi động lại thì không chấm lại cặp đã xong
    private async Task CheckPendingPairsAsync(IServiceProvider sp, AppDbContext db, Scan scan, AiUsageMeter aiMeter, Stopwatch watch, CancellationToken ct)
    {
        var pending = await db.PairMatches.Where(p => p.ScanId == scan.Id && p.AiStatus == AiStatus.Pending)
            .OrderByDescending(p => p.Layer1Score).ToListAsync(ct);
        var subs = scan.Submissions.ToDictionary(s => s.Id);
        // Code gốc cả lớp, tạo một lần cho cả lượt quét, để AI đếm một đoạn code có ở bao nhiêu bài
        var classSubmissions = scan.Submissions.Select(s => new SessionSubmission(s.ExternalId, s.SourceCode)).ToList();
        var toCheck = pending.Select(match => (Request: AnalysisController.ToCheckRequest(scan, match,
            subs[match.SubmissionAId], subs[match.SubmissionBId], classSubmissions), Match: match)).ToList();

        // Đo chung cả lượt: các cặp chấm cùng lúc nên số liệu lưu sau mỗi cặp gồm cả phần đã gọi của cặp đang chấm
        var configBefore = scan.PipelineConfig;
        await foreach (var match in CheckPairsAsync(sp, db, scan, toCheck, ct))
        {
            match.UpdatedAt = DateTimeOffset.UtcNow;
            scan.PipelineConfig = AddAiUsage(configBefore, aiMeter.Summary);
            await db.SaveChangesAsync(ct);
        }
        LogFinished(scan, pending, aiMeter.Summary, watch);
    }

    // Giao cả danh sách cho các worker AI chấm cùng lúc; kết quả ghi vào từng cặp lần lượt vì DbContext không dùng song song được.
    // AI lỗi thì cặp đó mang trạng thái failed và giữ nguyên kết quả đang có.
    private async IAsyncEnumerable<PairMatch> CheckPairsAsync(IServiceProvider sp, AppDbContext db, Scan scan,
        IReadOnlyList<(PairCheckRequest Request, PairMatch Match)> pairs, [EnumeratorCancellation] CancellationToken ct)
    {
        if (pairs.Count > 0) logger.LogInformation("{PublicId}: AI đang đánh giá {Total} cặp", scan.PublicId, pairs.Count);
        var nearlyDone = (int)Math.Ceiling(pairs.Count * 0.8);
        var finished = 0;
        var pairChecker = sp.GetRequiredService<IPairChecker>();
        var outcomes = pairChecker.CheckAllAsync(pairs.Select(p => p.Request).ToList(), ct);
        await foreach (var (index, result, error) in outcomes)
        {
            var match = pairs[index].Match;
            match.AiStatus = result?.Success == true ? AiStatus.Done : AiStatus.Failed;
            // Ghi mã cặp thay cho tên bài (thường là mã sinh viên); chi tiết đầy đủ nằm trong bảng ai_attempts
            if (match.AiStatus == AiStatus.Failed)
                logger.LogWarning("AI chấm lỗi cặp {PairId} của {PublicId}: {Reason}", match.Id, scan.PublicId, Short(error?.Message ?? result?.Error));

            // Lưu cả lượt thất bại, để còn biết AI trả gì và tốn bao nhiêu token
            db.AiAttempts.AddRange((result?.AttemptLogs ?? []).Select(log => ToAttempt(log, match.Id)));
            if (result?.Success == true)
            {
                match.RiskLevel = Enum.TryParse<Models.RiskLevel>(result.RiskLevel, true, out var risk) ? risk : match.RiskLevel;
                match.AiScore = result.SimilarityPercent;
                match.AiExplanation = result.Explanation;
                AnalysisController.SetAiLines(match, result.MatchedLinesA, result.MatchedLinesB);
            }
            if (++finished == nearlyDone && finished < pairs.Count)
                logger.LogInformation("{PublicId}: gần xong, AI đã đánh giá {Finished}/{Total} cặp", scan.PublicId, finished, pairs.Count);
            yield return match;
        }
    }

    // Mức dùng AI đã lưu của các lượt chạy trước (tìm template, hoặc lượt chạy bị lỗi) cộng phần vừa đo
    private static AiUsageSummary TotalAiUsage(string? pipelineConfig, AiUsageSummary added)
    {
        var old = JsonNode.Parse(pipelineConfig ?? "{}")!["ai_usage"]?.Deserialize<AiUsageSummary>() ?? new AiUsageSummary(0, 0, 0, 0);
        return new AiUsageSummary(old.RequestCount + added.RequestCount, old.PromptTokens + added.PromptTokens,
            old.CompletionTokens + added.CompletionTokens, old.DurationMs + added.DurationMs);
    }

    private static string AddAiUsage(string? pipelineConfig, AiUsageSummary added)
    {
        var config = JsonNode.Parse(pipelineConfig ?? "{}")!.AsObject();
        config["ai_usage"] = JsonSerializer.SerializeToNode(TotalAiUsage(pipelineConfig, added));
        return config.ToJsonString();
    }

    private async Task MarkFailedAsync(Guid scanId, string message, AiUsageSummary usage)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var scan = await db.Scans.FirstOrDefaultAsync(s => s.Id == scanId);
            if (scan == null) return;
            if (scan.Source == ScanSource.Upload)
            {
                // Kết quả so khớp của phiên upload vẫn dùng được, chỉ phần AI hỏng
                var pending = await db.PairMatches.Where(p => p.ScanId == scanId && p.AiStatus == AiStatus.Pending).ToListAsync();
                foreach (var match in pending) match.AiStatus = AiStatus.Failed;
            }
            else
            {
                // Đã done nghĩa là kết quả kèm token đã lưu xong rồi mới lỗi: không cộng lần nữa
                if (scan.Status != Models.ScanStatus.Done) scan.PipelineConfig = AddAiUsage(scan.PipelineConfig, usage);
                scan.Status = Models.ScanStatus.Failed;
                scan.ErrorMessage = message;
                scan.FinishedAt = DateTimeOffset.UtcNow;
            }
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Không ghi được trạng thái failed cho scan {ScanId}", scanId);
        }
    }

    // Một lần thử của AI -> một dòng bảng ai_attempts
    private static AiAttempt ToAttempt(AiAttemptLog log, Guid pairMatchId) => new()
    {
        Id = Guid.NewGuid(),
        PairMatchId = pairMatchId,
        PromptVersion = log.PromptVersion,
        AttemptNo = log.AttemptNo,
        ToolCalls = JsonSerializer.Serialize(log.ToolCalls.Select(t => new
        {
            name = Clean(t.Name), arguments = Clean(t.Arguments), result = Clean(t.Result),
        })),
        RawResponse = Clean(log.RawResponse),
        ValidationError = Clean(log.ValidationError),
        PromptTokens = log.PromptTokens,
        CompletionTokens = log.CompletionTokens,
        LatencyMs = (int)log.LatencyMs,
        CreatedAt = DateTimeOffset.UtcNow,
    };

    // PostgreSQL không lưu được ký tự NUL; AI trả về ký tự này thì cả scan sẽ không ghi được
    // Lý do có thể kèm nguyên văn câu trả lời của dịch vụ AI: chỉ giữ một dòng, 300 ký tự
    private static string? Short(string? text)
    {
        var line = text?.ReplaceLineEndings(" ");
        return line?.Length > 300 ? line[..300] + "..." : line;
    }

    [return: NotNullIfNotNull(nameof(text))]
    private static string? Clean(string? text) => text?.Replace("\0", "");

    public static Models.RiskLevel RiskFromScore(double score) =>
        score >= HighFrom ? Models.RiskLevel.High : score >= MediumFrom ? Models.RiskLevel.Medium : Models.RiskLevel.Low;
}
