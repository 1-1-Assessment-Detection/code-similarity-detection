using CodeSimilarity.Api.Data;
using Microsoft.AspNetCore.Mvc;

namespace CodeSimilarity.Api.Controllers;

[ApiController]
[Route("health")]
public class HealthController(AppDbContext db) : ControllerBase
{
    // Kiểm tra kết nối database: succeed nếu kết nối được, ngược lại failed
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        bool connected;
        try
        {
            connected = await db.Database.CanConnectAsync(ct);
        }
        catch
        {
            connected = false;
        }

        return connected
            ? Ok(new { status = "succeed" })
            : StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = "failed" });
    }
}
