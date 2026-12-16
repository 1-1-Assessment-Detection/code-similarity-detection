using System.Text.Json;
using System.Threading.Channels;
using CodeSimilarity.AIHarness;
using CodeSimilarity.Api.Controllers;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CodeSimilarity.Api.Services;

/// <summary>Hàng đợi các scan (nhóm 1.2 gửi qua API) đang chờ xử lý.</summary>
public class ScanQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();
    public void Enqueue(Guid scanId) => _channel.Writer.TryWrite(scanId);
    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}

/// <summary>
/// Chạy nền: lấy scan từ hàng đợi, chạy luồng so khớp, nhờ AI xem các cặp vùng xám, lưu kết quả và đổi trạng thái sang done.
/// Khi khởi động lại, các scan còn dở (processing) được đưa vào hàng đợi chạy lại.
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
            try { await ProcessAsync(scanId, ct); }
            // Một scan lỗi (kể cả hết giờ) không được làm dừng worker; chỉ dừng khi host đang tắt
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogError(ex, "Xử lý scan {ScanId} thất bại", scanId);
                await MarkFailedAsync(scanId, ex.Message);
            }
        }
    }

    private async Task RequeueUnfinishedAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ids = await db.Scans.Where(s => s.Source == ScanSource.Api
                && (s.Status == Models.ScanStatus.Processing || s.Status == Models.ScanStatus.Queued)).Select(s => s.Id).ToListAsync(ct);
            foreach (var id in ids) queue.Enqueue(id);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning("Không nạp lại được các scan dở dang: {Message}", ex.Message);
        }
    }

    private async Task ProcessAsync(Guid scanId, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();

        var scan = await db.Scans.Include(s => s.Submissions).FirstOrDefaultAsync(s => s.Id == scanId, ct);
        if (scan == null || scan.Status == Models.ScanStatus.Done) return;

        scan.StartedAt = DateTimeOffset.UtcNow;
        var language = scan.Language == ScanLanguage.Python ? "python" : "cpp";
        var files = scan.Submissions.Select(s => new InputFile(s.ExternalId, s.SourceCode)).ToList();

        var output = await AnalysisPipeline.RunAsync(files, scan.TemplateCode, language,
            sp.GetService<AiTemplateDetector>(), sp.GetRequiredService<IOptions<PairSelectionOptions>>().Value, ct);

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
        var checker = sp.GetRequiredService<IPairChecker>();
        foreach (var request in output.AiCandidates)
        {
            var match = pairs.First(x => (x.Pair.NameA == request.NameA && x.Pair.NameB == request.NameB)).Match;
            match.AiStatus = AiStatus.Failed;
            try
            {
                var result = await checker.CheckAsync(request, ct);
                if (!result.Success) continue;
                match.AiStatus = AiStatus.Done;
                match.RiskLevel = Enum.TryParse<Models.RiskLevel>(result.RiskLevel, true, out var risk) ? risk : match.RiskLevel;
                match.AiExplanation = result.Explanation;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning("AI kiểm tra cặp {A}/{B} lỗi: {Message}", request.NameA, request.NameB, ex.Message);
            }
        }
        db.PairMatches.AddRange(pairs.Select(x => x.Match));

        scan.PipelineConfig = JsonSerializer.Serialize(new
        {
            k = AnalysisPipeline.K, w = AnalysisPipeline.W,
            skipped = output.Skipped, warnings = output.Warnings,
        });
        scan.Status = Models.ScanStatus.Done;
        scan.FinishedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private async Task MarkFailedAsync(Guid scanId, string message)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var scan = await db.Scans.FirstOrDefaultAsync(s => s.Id == scanId);
            if (scan == null) return;
            scan.Status = Models.ScanStatus.Failed;
            scan.ErrorMessage = message;
            scan.FinishedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Không ghi được trạng thái failed cho scan {ScanId}", scanId);
        }
    }

    public static Models.RiskLevel RiskFromScore(double score) =>
        score >= HighFrom ? Models.RiskLevel.High : score >= MediumFrom ? Models.RiskLevel.Medium : Models.RiskLevel.Low;
}
