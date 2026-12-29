using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Dtos;
using CodeSimilarity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Services.Portal;

/// <summary>Người đang xem số liệu. Admin xem thêm được lượt gọi không thuộc tài khoản nào.</summary>
public record UsageViewer(Guid UserId, bool IsAdmin);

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
    public static async Task<UsageResponse> BuildAsync(AppDbContext db, UsageViewer viewer, string range, string? keyId,
        DateTimeOffset nowUtc, CancellationToken ct)
    {
        var hourly = range == "today";
        var (from, today, days) = Period(range, nowUtc);
        var (fromUtc, endUtc) = (from.ToUniversalTime(), today.AddDays(1).ToUniversalTime());

        var legacyOnly = keyId == ApiKeys.LegacyId;
        Guid? oneKey = Guid.TryParse(keyId, out var parsed) ? parsed : null;

        var visible = VisibleKeyIds(db, viewer);
        var requestQuery = db.ApiRequests.AsNoTracking().Where(r => r.CreatedAt >= fromUtc && r.CreatedAt < endUtc
            && (visible.Contains(r.ApiKeyId) || (viewer.IsAdmin && r.ApiKeyId == null)));
        var scanQuery = db.Scans.AsNoTracking().Where(s => s.Source == ScanSource.Api && s.CreatedAt >= fromUtc && s.CreatedAt < endUtc
            && (visible.Contains(s.ApiKeyId) || (viewer.IsAdmin && s.ApiKeyId == null)));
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

        var requests = await requestQuery.Select(r => new { r.ApiKeyId, r.Endpoint, r.StatusCode, r.CreatedAt }).ToListAsync(ct);
        var scans = await scanQuery.Select(s => new { s.ApiKeyId, s.Status, s.CreatedAt, s.PipelineConfig, Submissions = s.Submissions.Count })
            .ToListAsync(ct);

        var series = Enumerable.Range(0, hourly ? 24 : days)
            .Select(i => new UsageBucketDto((hourly ? today.AddHours(i) : from.AddDays(i)).ToString("yyyy-MM-dd'T'HH:mm:sszzz"), [], [], []))
            .ToList();
        UsageBucketDto BucketAt(DateTimeOffset at)
        {
            var local = at.ToOffset(Vietnam);
            return series[hourly ? (int)(local - today).TotalHours : (local.Date - from.Date).Days];
        }
        foreach (var r in requests)
        {
            var bucket = BucketAt(r.CreatedAt);
            Increment(bucket.ByKey, KeyOf(r.ApiKeyId));
            Increment(bucket.ByEndpoint, r.Endpoint);
        }
        foreach (var s in scans)
        {
            var used = AiTokens(s.PipelineConfig) ?? 0;
            if (used == 0) continue;
            var tokens = BucketAt(s.CreatedAt).TokensByKey;
            tokens[KeyOf(s.ApiKeyId)] = tokens.GetValueOrDefault(KeyOf(s.ApiKeyId)) + used;
        }

        var endpoints = requests.GroupBy(r => r.Endpoint)
            .Select(g => new EndpointUsageDto(g.Key, g.Count(), g.Count(r => r.StatusCode is >= 200 and < 300), g.Count(r => r.StatusCode is < 200 or >= 300)))
            .OrderByDescending(e => e.Requests).ThenBy(e => e.Endpoint)
            .ToList();

        var totals = new UsageTotals(requests.Count,
            scans.Where(s => s.Status == Models.ScanStatus.Done).Sum(s => s.Submissions),
            scans.Sum(s => AiTokens(s.PipelineConfig) ?? 0));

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
    public static async Task<RequestLogResponse> LogAsync(AppDbContext db, UsageViewer viewer, string range, string? keyId,
        bool errorsOnly, long? before, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var query = LogQuery(db, viewer, range, keyId, errorsOnly, nowUtc);
        if (before != null) query = query.Where(r => r.Id < before);

        // Lấy dư một dòng để biết còn trang sau không
        var rows = await LogRows(db, query).Take(LogPageSize + 1).ToListAsync(ct);
        var items = rows.Select(r => new RequestLogDto(r.Id, r.CreatedAt, r.KeyName ?? ApiKeys.LegacyName,
            r.Endpoint, r.StatusCode, AiTokens(r.PipelineConfig))).ToList();
        var more = items.Count > LogPageSize;
        if (more) items.RemoveAt(LogPageSize);
        return new RequestLogResponse(items, more ? items[^1].Id : null);
    }

    /// <summary>Mọi dòng nhật ký theo bộ lọc, dạng CSV, mới nhất trước. Thời điểm theo giờ Việt Nam.</summary>
    public static async Task<string> ExportAsync(AppDbContext db, UsageViewer viewer, string range, string? keyId,
        bool errorsOnly, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var csv = new StringBuilder("Thời điểm (GMT+7),Tên khóa,Endpoint,Mã trả về,Token AI\r\n");
        var rows = LogRows(db, LogQuery(db, viewer, range, keyId, errorsOnly, nowUtc));
        await foreach (var r in rows.AsAsyncEnumerable().WithCancellation(ct))
            csv.Append(r.CreatedAt.ToOffset(Vietnam).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
                .Append(',').Append(CsvCell(r.KeyName ?? ApiKeys.LegacyName))
                .Append(',').Append(CsvCell(r.Endpoint))
                .Append(',').Append(r.StatusCode)
                .Append(',').Append(AiTokens(r.PipelineConfig))
                .Append("\r\n");
        return csv.ToString();
    }

    // Tên khóa do người dùng đặt: ô bắt đầu bằng các ký tự này bị Excel coi là công thức nên thêm dấu nháy đơn phía trước
    private static string CsvCell(string text)
    {
        if (text.Length > 0 && "=+-@\t\r\n".Contains(text[0])) text = "'" + text;
        return text.AsSpan().IndexOfAny(",\"\r\n") >= 0 ? $"\"{text.Replace("\"", "\"\"")}\"" : text;
    }

    private record LogRow(long Id, DateTimeOffset CreatedAt, string Endpoint, int StatusCode, string? KeyName, string? PipelineConfig);

    private static IQueryable<ApiRequest> LogQuery(AppDbContext db, UsageViewer viewer, string range, string? keyId,
        bool errorsOnly, DateTimeOffset nowUtc)
    {
        var (from, today, _) = Period(range, nowUtc);
        var (fromUtc, endUtc) = (from.ToUniversalTime(), today.AddDays(1).ToUniversalTime());
        var visible = VisibleKeyIds(db, viewer);
        var query = db.ApiRequests.AsNoTracking().Where(r => r.CreatedAt >= fromUtc && r.CreatedAt < endUtc
            && (visible.Contains(r.ApiKeyId) || (viewer.IsAdmin && r.ApiKeyId == null)));
        if (keyId == ApiKeys.LegacyId) query = query.Where(r => r.ApiKeyId == null);
        else if (Guid.TryParse(keyId, out var key)) query = query.Where(r => r.ApiKeyId == key);
        if (errorsOnly) query = query.Where(r => r.StatusCode < 200 || r.StatusCode >= 300);
        return query;
    }

    private static IQueryable<LogRow> LogRows(AppDbContext db, IQueryable<ApiRequest> query) =>
        query.OrderByDescending(r => r.Id).Select(r => new LogRow(r.Id, r.CreatedAt, r.Endpoint, r.StatusCode,
            db.ApiKeys.Where(k => k.Id == r.ApiKeyId).Select(k => k.Name).FirstOrDefault(),
            db.Scans.Where(s => s.Id == r.ScanId).Select(s => s.PipelineConfig).FirstOrDefault()));

    // Khóa mà người xem được thấy số liệu
    private static IQueryable<Guid?> VisibleKeyIds(AppDbContext db, UsageViewer viewer) =>
        db.ApiKeys.Where(k => k.UserId == viewer.UserId || (viewer.IsAdmin && k.UserId == null)).Select(k => (Guid?)k.Id);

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

    // pipeline_config.ai_usage do ScanWorker ghi; chưa có (đang xử lý, AI tắt) hoặc hỏng thì null
    private static long? AiTokens(string? pipelineConfig)
    {
        if (string.IsNullOrEmpty(pipelineConfig)) return null;
        try
        {
            if (JsonNode.Parse(pipelineConfig)?["ai_usage"] is not { } usage) return null;
            return (usage["prompt_tokens"]?.GetValue<long>() ?? 0) + (usage["completion_tokens"]?.GetValue<long>() ?? 0);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }
}
