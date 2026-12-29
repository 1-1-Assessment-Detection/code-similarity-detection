using System.Text;
using CodeSimilarity.Api.Data;
using CodeSimilarity.Api.Dtos;
using CodeSimilarity.Api.Filters;
using CodeSimilarity.Api.Models;
using CodeSimilarity.Api.Services.Auth;
using CodeSimilarity.Api.Services.Portal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CodeSimilarity.Api.Controllers;

/// <summary>
/// API cho trang nhà phát triển (apps/developer): khóa API, mức dùng. Không dùng X-API-Key.
/// Mọi endpoint ở đây đi qua <see cref="PortalAccessFilter"/>: đăng nhập Google và role developer hoặc admin.
/// Mỗi tài khoản chỉ thấy và quản lý khóa của mình, kể cả admin.
/// </summary>
[ApiController]
[Route("api/v1/portal")]
[ServiceFilter(typeof(PortalAccessFilter))]
public class PortalController(AppDbContext db, TimeProvider time) : ControllerBase
{
    private const int MaxNameLength = 100;
    // Số khóa còn hiệu lực tối đa của một tài khoản (giao diện có hằng số cùng tên trong KeysPage.tsx)
    private const int MaxActiveKeys = 10;

    private Guid CurrentUserId => User.UserId()!.Value;   // PortalAccessFilter đã bảo đảm có đăng nhập

    // Trang nhà phát triển gọi khi mở: 200 = được vào, 401 = cần đăng nhập Google, 403 = chưa được cấp quyền
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var user = (await db.Users.FindAsync([CurrentUserId], ct))!;
        return Ok(new UserDto(user.Id, user.Name, user.Email));
    }

    // Khóa còn hiệu lực của tài khoản đang đăng nhập, mới nhất trước.
    // include_revoked=true: kèm khóa đã thu hồi (web dùng để giữ màu từng khóa cố định trên biểu đồ)
    [HttpGet("keys")]
    public async Task<IActionResult> Keys([FromQuery(Name = "include_revoked")] bool includeRevoked, CancellationToken ct)
    {
        var userId = CurrentUserId;
        var keys = await db.ApiKeys.AsNoTracking()
            .Where(k => k.UserId == userId && (includeRevoked || k.RevokedAt == null))
            .OrderByDescending(k => k.CreatedAt).ToListAsync(ct);
        return Ok(keys.Select(ToDto));
    }

    [HttpPost("keys")]
    public async Task<IActionResult> Create([FromBody] CreateKeyRequest request, CancellationToken ct)
    {
        if (CleanName(request.Name) is not { } name) return BadName();
        // Khóa dòng tài khoản tới khi lưu xong, để nhiều yêu cầu cùng lúc không vượt giới hạn
        var userId = CurrentUserId;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM users WHERE id = {userId} FOR NO KEY UPDATE", ct);
        if (await db.ApiKeys.CountAsync(k => k.UserId == userId && k.RevokedAt == null, ct) >= MaxActiveKeys)
            return Conflict(new ErrorResponse("key_limit_reached", $"Đã đủ {MaxActiveKeys} khóa đang dùng. Hãy thu hồi bớt khóa để tạo khóa mới."));

        var made = ApiKeys.Generate();
        var key = new ApiKey
        {
            Id = Guid.NewGuid(), Name = name, UserId = userId,
            PublicId = made.PublicId, KeyHash = made.Hash, Prefix = made.Prefix, Last4 = made.Last4,
            CreatedAt = time.GetUtcNow(),
        };
        db.ApiKeys.Add(key);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return StatusCode(StatusCodes.Status201Created, new CreatedKeyResponse(ToDto(key), made.Secret));
    }

    [HttpPatch("keys/{id:guid}")]
    public async Task<IActionResult> Rename(Guid id, [FromBody] RenameKeyRequest request, CancellationToken ct)
    {
        var key = await ActiveKeyAsync(id, ct);
        if (key == null) return KeyNotFound();
        if (CleanName(request.Name) is not { } name) return BadName();
        key.Name = name;
        await db.SaveChangesAsync(ct);
        return Ok(ToDto(key));
    }

    // Thu hồi: giữ dòng để sổ ghi và số liệu Usage còn nguyên
    [HttpDelete("keys/{id:guid}")]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken ct)
    {
        var key = await ActiveKeyAsync(id, ct);
        if (key == null) return KeyNotFound();
        key.RevokedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    // range: today | 7d | 30d; key_id: id khóa hoặc "legacy" (khóa cấu hình cũ)
    // Số liệu chỉ gồm khóa của mình; lượt gọi không thuộc tài khoản nào (khóa cấu hình, khóa tạo trước 005) chỉ admin thấy
    [HttpGet("usage")]
    public async Task<IActionResult> Usage([FromQuery] string range = "today",
        [FromQuery(Name = "key_id")] string? keyId = null, CancellationToken ct = default) =>
        BadFilter(range, keyId) ?? Ok(await UsageReport.BuildAsync(db, await ViewerAsync(ct), range, keyId, time.GetUtcNow(), ct));

    // Nhật ký từng lượt gọi, cùng bộ lọc với usage; before: next của trang trước
    [HttpGet("requests")]
    public async Task<IActionResult> Requests([FromQuery] string range = "today", [FromQuery(Name = "key_id")] string? keyId = null,
        [FromQuery(Name = "errors_only")] bool errorsOnly = false, [FromQuery] long? before = null, CancellationToken ct = default) =>
        BadFilter(range, keyId) ?? Ok(await UsageReport.LogAsync(db, await ViewerAsync(ct), range, keyId, errorsOnly, before, time.GetUtcNow(), ct));

    // Cùng bộ lọc với requests nhưng trả mọi dòng thành một tệp CSV (UTF-8 có BOM để Excel đọc đúng tiếng Việt)
    [HttpGet("requests/export")]
    public async Task<IActionResult> ExportRequests([FromQuery] string range = "today", [FromQuery(Name = "key_id")] string? keyId = null,
        [FromQuery(Name = "errors_only")] bool errorsOnly = false, CancellationToken ct = default)
    {
        if (BadFilter(range, keyId) is { } bad) return bad;
        var csv = await UsageReport.ExportAsync(db, await ViewerAsync(ct), range, keyId, errorsOnly, time.GetUtcNow(), ct);
        return File(Encoding.UTF8.GetBytes('\uFEFF' + csv), "text/csv; charset=utf-8", $"nhat-ky-api-{range}.csv");
    }

    private IActionResult? BadFilter(string range, string? keyId)
    {
        if (!UsageReport.IsRange(range))
            return BadRequest(new ErrorResponse("bad_request", "range chỉ nhận today, 7d hoặc 30d."));
        if (keyId != null && keyId != ApiKeys.LegacyId && !Guid.TryParse(keyId, out _))
            return BadRequest(new ErrorResponse("bad_request", "key_id không hợp lệ."));
        return null;
    }

    private async Task<UsageViewer> ViewerAsync(CancellationToken ct)
    {
        var user = (await db.Users.FindAsync([CurrentUserId], ct))!;
        return new UsageViewer(user.Id, user.Role == UserRoles.Admin);
    }

    // Khóa của người khác coi như không tồn tại
    private Task<ApiKey?> ActiveKeyAsync(Guid id, CancellationToken ct)
    {
        var userId = CurrentUserId;
        return db.ApiKeys.FirstOrDefaultAsync(k => k.Id == id && k.UserId == userId && k.RevokedAt == null, ct);
    }

    private static string? CleanName(string? name) =>
        name?.Trim() is { Length: > 0 and <= MaxNameLength } trimmed ? trimmed : null;

    private BadRequestObjectResult BadName() =>
        BadRequest(new ErrorResponse("bad_request", $"Tên khóa bắt buộc, tối đa {MaxNameLength} ký tự."));

    private NotFoundObjectResult KeyNotFound() =>
        NotFound(new ErrorResponse("not_found", "Không tìm thấy khóa, hoặc khóa đã bị thu hồi."));

    private static ApiKeyDto ToDto(ApiKey k) => new(k.Id, k.Name, k.PublicId,
        ApiKeys.Mask(k.Prefix, k.Last4), k.CreatedAt, k.LastUsedAt, k.RevokedAt);
}
