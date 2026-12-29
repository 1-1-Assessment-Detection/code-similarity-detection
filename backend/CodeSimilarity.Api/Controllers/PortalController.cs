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
/// API cho trang nhà phát triển (apps/developer): dự án, khóa API, mức dùng. Không dùng X-API-Key.
/// Mọi endpoint ở đây đi qua <see cref="PortalAccessFilter"/>: đăng nhập Google và role developer hoặc admin.
/// </summary>
[ApiController]
[Route("api/v1/portal")]
[ServiceFilter(typeof(PortalAccessFilter))]
public class PortalController(AppDbContext db, TimeProvider time) : ControllerBase
{
    private const int MaxNameLength = 100;
    // Số khóa còn hiệu lực tối đa của một dự án (giao diện có hằng số cùng tên trong KeysPage.tsx)
    private const int MaxActiveKeys = 10;

    // Trang nhà phát triển gọi khi mở: 200 = được vào, 401 = cần đăng nhập Google, 403 = chưa được cấp quyền
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var user = (await db.Users.FindAsync([User.UserId()!.Value], ct))!;
        return Ok(new UserDto(user.Id, user.Name, user.Email));
    }

    [HttpGet("projects")]
    public async Task<IActionResult> Projects(CancellationToken ct) =>
        Ok(await db.ApiProjects.AsNoTracking().OrderBy(p => p.Name).Select(p => new ProjectDto(p.Id, p.Name)).ToListAsync(ct));

    // Khóa còn hiệu lực, mới nhất trước
    [HttpGet("keys")]
    // include_revoked=true: kèm khóa đã thu hồi (web dùng để giữ màu từng khóa cố định trên biểu đồ)
    public async Task<IActionResult> Keys([FromQuery(Name = "project_id")] Guid? projectId,
        [FromQuery(Name = "include_revoked")] bool includeRevoked, CancellationToken ct)
    {
        var query = db.ApiKeys.AsNoTracking().Include(k => k.Project).Where(k => includeRevoked || k.RevokedAt == null);
        if (projectId != null) query = query.Where(k => k.ProjectId == projectId);
        var keys = await query.OrderByDescending(k => k.CreatedAt).ToListAsync(ct);
        return Ok(keys.Select(ToDto));
    }

    [HttpPost("keys")]
    public async Task<IActionResult> Create([FromBody] CreateKeyRequest request, CancellationToken ct)
    {
        if (CleanName(request.Name) is not { } name) return BadName();
        // Khóa dòng dự án tới khi lưu xong, để nhiều yêu cầu cùng lúc không vượt giới hạn
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var project = (await db.ApiProjects.FromSql($"SELECT * FROM api_projects WHERE id = {request.ProjectId} FOR UPDATE").ToListAsync(ct)).SingleOrDefault();
        if (project == null) return BadRequest(new ErrorResponse("bad_request", "Dự án không tồn tại."));
        if (await db.ApiKeys.CountAsync(k => k.ProjectId == project.Id && k.RevokedAt == null, ct) >= MaxActiveKeys)
            return Conflict(new ErrorResponse("key_limit_reached", $"Đã đủ {MaxActiveKeys} khóa đang dùng. Hãy thu hồi bớt khóa để tạo khóa mới."));

        var made = ApiKeys.Generate();
        var key = new ApiKey
        {
            Id = Guid.NewGuid(), Name = name, ProjectId = project.Id, Project = project,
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
    [HttpGet("usage")]
    public async Task<IActionResult> Usage([FromQuery] string range = "today", [FromQuery(Name = "project_id")] Guid? projectId = null,
        [FromQuery(Name = "key_id")] string? keyId = null, CancellationToken ct = default)
    {
        return BadFilter(range, keyId) ?? Ok(await UsageReport.BuildAsync(db, range, projectId, keyId, time.GetUtcNow(), ct));
    }

    // Nhật ký từng lượt gọi, cùng bộ lọc với usage; before: next của trang trước
    [HttpGet("requests")]
    public async Task<IActionResult> Requests([FromQuery] string range = "today", [FromQuery(Name = "key_id")] string? keyId = null,
        [FromQuery(Name = "errors_only")] bool errorsOnly = false, [FromQuery] long? before = null, CancellationToken ct = default) =>
        BadFilter(range, keyId) ?? Ok(await UsageReport.LogAsync(db, range, keyId, errorsOnly, before, time.GetUtcNow(), ct));

    private IActionResult? BadFilter(string range, string? keyId)
    {
        if (!UsageReport.IsRange(range))
            return BadRequest(new ErrorResponse("bad_request", "range chỉ nhận today, 7d hoặc 30d."));
        if (keyId != null && keyId != ApiKeys.LegacyId && !Guid.TryParse(keyId, out _))
            return BadRequest(new ErrorResponse("bad_request", "key_id không hợp lệ."));
        return null;
    }

    private Task<ApiKey?> ActiveKeyAsync(Guid id, CancellationToken ct) =>
        db.ApiKeys.Include(k => k.Project).FirstOrDefaultAsync(k => k.Id == id && k.RevokedAt == null, ct);

    private static string? CleanName(string? name) =>
        name?.Trim() is { Length: > 0 and <= MaxNameLength } trimmed ? trimmed : null;

    private BadRequestObjectResult BadName() =>
        BadRequest(new ErrorResponse("bad_request", $"Tên khóa bắt buộc, tối đa {MaxNameLength} ký tự."));

    private NotFoundObjectResult KeyNotFound() =>
        NotFound(new ErrorResponse("not_found", "Không tìm thấy khóa, hoặc khóa đã bị thu hồi."));

    private static ApiKeyDto ToDto(ApiKey k) => new(k.Id, k.Name, new ProjectDto(k.Project.Id, k.Project.Name), k.PublicId,
        ApiKeys.Mask(k.Prefix, k.Last4), k.CreatedAt, k.LastUsedAt, k.RevokedAt);
}
