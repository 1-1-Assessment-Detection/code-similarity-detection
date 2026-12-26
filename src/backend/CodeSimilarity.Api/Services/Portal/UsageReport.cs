using System.Text.Json;
using System.Text.Json.Nodes;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Dtos;
using CodeSimilarity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Services.Portal;

/// <summary>
/// Số liệu màn Usage: request theo sổ api_requests, bài nộp và token AI theo các lượt quét do API tạo.
/// Gom theo giờ Việt Nam: "today" = từng giờ từ 00:00 hôm nay, "7d"/"30d" = từng ngày, tính cả hôm nay.
/// </summary>
public static class UsageReport
{
    private static readonly TimeSpan Vietnam = TimeSpan.FromHours(7);
    private const int LogPageSize = 20;

    public static bool IsRange(string range) => range is "today" or "7d" or "30d";

    /// <param name="keyId">id khóa, hoặc <see cref="ApiKeys.LegacyId"/>; null = mọi khóa.</param>
    public static async Task<UsageResponse> BuildAsync(AppDbContext db, string range, Guid? projectId, string? keyId,
        DateTimeOffset nowUtc, CancellationToken ct)
    {
        var hourly = range == "today";
        var (from, today, days) = Period(range, nowUtc);
        var (fromUtc, endUtc) = (from.ToUniversalTime(), today.AddDays(1).ToUniversalTime());

        var legacyOnly = keyId == ApiKeys.LegacyId;
        Guid? oneKey = Guid.TryParse(keyId, out var parsed) ? parsed : null;

        var requestQuery = db.ApiRequests.AsNoTracking().Where(r => r.CreatedAt >= fromUtc && r.CreatedAt < endUtc);
        var scanQuery = db.Scans.AsNoTracking().Where(s => s.Source == ScanSource.Api && s.CreatedAt >= fromUtc && s.CreatedAt < endUtc);
        if (legacyOnly)
        {
            requestQuery = requestQuery.Where(r => r.ApiKeyId == null);
            scanQuery = scanQuery.Where(s => s.ApiKeyId == null);
        }
        else if (oneKey != null)
        {
            requestQuery = requestQuery.Where(r => r.ApiKeyId == oneKey);
            scanQuery = scanQuery.Where(s => s.ApiKeyId == oneKey);
        }
        if (projectId != null)
        {
            requestQuery = requestQuery.Where(r => db.ApiKeys.Any(k => k.Id == r.ApiKeyId && k.ProjectId == projectId));
            scanQuery = scanQuery.Where(s => db.ApiKeys.Any(k => k.Id == s.ApiKeyId && k.ProjectId == projectId));
        }

        var requests = await requestQuery.Select(r => new { r.ApiKeyId, r.Endpoint, r.StatusCode, r.CreatedAt }).ToListAsync(ct);
        var scans = await scanQuery.Select(s => new { s.ApiKeyId, s.Status, s.PipelineConfig, Submissions = s.Submissions.Count })
            .ToListAsync(ct);

        var series = Enumerable.Range(0, hourly ? 24 : days)
            .Select(i => new UsageBucketDto((hourly ? today.AddHours(i) : from.AddDays(i)).ToString("yyyy-MM-dd'T'HH:mm:sszzz"), [], []))
            .ToList();
        foreach (var r in requests)
        {
            var local = r.CreatedAt.ToOffset(Vietnam);
            var bucket = series[hourly ? (int)(local - today).TotalHours : (local.Date - from.Date).Days];
            Increment(bucket.ByKey, KeyOf(r.ApiKeyId));
            Increment(bucket.ByEndpoint, r.Endpoint);
        }

        var endpoints = requests.GroupBy(r => r.Endpoint)
            .Select(g => new EndpointUsageDto(g.Key, g.Count(), g.Count(r => r.StatusCode is >= 200 and < 300), g.Count(r => r.StatusCode is < 200 or >= 300)))
            .OrderByDescending(e => e.Requests).ThenBy(e => e.Endpoint)
            .ToList();

        var totals = new UsageTotals(requests.Count,
            scans.Where(s => s.Status == Models.ScanStatus.Done).Sum(s => s.Submissions),
            scans.Sum(s => AiTokens(s.PipelineConfig)));

        var usedIds = requests.Select(r => r.ApiKeyId).Concat(scans.Select(s => s.ApiKeyId)).Distinct().ToList();
        var realIds = usedIds.OfType<Guid>().ToList();
        var keys = (await db.ApiKeys.AsNoTracking().Where(k => realIds.Contains(k.Id)).ToListAsync(ct))
            .Select(k => new UsageKeyDto(k.Id.ToString(), k.Name, k.RevokedAt != null))
            .OrderBy(k => k.Name)
            .ToList();
        if (usedIds.Contains(null)) keys.Add(new UsageKeyDto(ApiKeys.LegacyId, ApiKeys.LegacyName, false));

        return new UsageResponse(range, hourly ? "hour" : "day", totals, keys, series, endpoints);
    }

    /// <summary>Nhật ký từng lượt gọi, mới nhất trước, mỗi lần một trang.</summary>
    /// <param name="before">Chỉ lấy các lượt có id nhỏ hơn (next của trang trước); null = trang đầu.</param>
    public static async Task<RequestLogResponse> LogAsync(AppDbContext db, string range, string? keyId, bool errorsOnly,
        long? before, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var (from, today, _) = Period(range, nowUtc);
        var (fromUtc, endUtc) = (from.ToUniversalTime(), today.AddDays(1).ToUniversalTime());
        var query = db.ApiRequests.AsNoTracking().Where(r => r.CreatedAt >= fromUtc && r.CreatedAt < endUtc);
        if (keyId == ApiKeys.LegacyId) query = query.Where(r => r.ApiKeyId == null);
        else if (Guid.TryParse(keyId, out var key)) query = query.Where(r => r.ApiKeyId == key);
        if (errorsOnly) query = query.Where(r => r.StatusCode < 200 || r.StatusCode >= 300);
        if (before != null) query = query.Where(r => r.Id < before);

        // Lấy dư một dòng để biết còn trang sau không
        var items = await query.OrderByDescending(r => r.Id).Take(LogPageSize + 1)
            .Select(r => new RequestLogDto(r.Id, r.CreatedAt,
                db.ApiKeys.Where(k => k.Id == r.ApiKeyId).Select(k => k.Name).FirstOrDefault() ?? ApiKeys.LegacyName,
                r.Endpoint, r.StatusCode))
            .ToListAsync(ct);
        var more = items.Count > LogPageSize;
        if (more) items.RemoveAt(LogPageSize);
        return new RequestLogResponse(items, more ? items[^1].Id : null);
    }

    // Ngày đầu của khoảng và hôm nay (00:00 giờ Việt Nam)
    private static (DateTimeOffset From, DateTimeOffset Today, int Days) Period(string range, DateTimeOffset nowUtc)
    {
        var days = range switch { "7d" => 7, "30d" => 30, _ => 1 };
        var today = new DateTimeOffset(nowUtc.ToOffset(Vietnam).Date, Vietnam);
        return (today.AddDays(1 - days), today, days);
    }

    private static string KeyOf(Guid? id) => id?.ToString() ?? ApiKeys.LegacyId;

    private static void Increment(Dictionary<string, int> counts, string key) =>
        counts[key] = counts.GetValueOrDefault(key) + 1;

    // pipeline_config.ai_usage do ScanWorker ghi; chưa có (đang xử lý, AI tắt) hoặc hỏng thì tính 0
    private static long AiTokens(string? pipelineConfig)
    {
        if (string.IsNullOrEmpty(pipelineConfig)) return 0;
        try
        {
            var usage = JsonNode.Parse(pipelineConfig)?["ai_usage"];
            return (usage?["prompt_tokens"]?.GetValue<long>() ?? 0) + (usage?["completion_tokens"]?.GetValue<long>() ?? 0);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException)
        {
            return 0;
        }
    }
}
