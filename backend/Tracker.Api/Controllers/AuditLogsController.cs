using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Tracker.Api.Data;
using Tracker.Api.Models;

namespace Tracker.Api.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = "Admin")]
[EnableRateLimiting("api")]
public class AuditLogsController : ControllerBase
{
    public const int MaxPageSize = 100;
    public const int DefaultPageSize = 50;

    private readonly TrackerDbContext _db;

    public AuditLogsController(TrackerDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IReadOnlyList<AuditLogResponse>>> GetAuditLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(page, 1);
        var safePageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var logs = await _db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAtUtc)
            .ThenByDescending(a => a.Id)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .Select(a => new AuditLogResponse(
                a.Id,
                a.TenantId,
                a.ActorUserId,
                a.Action,
                a.TargetType,
                a.TargetId,
                a.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(logs);
    }
}
