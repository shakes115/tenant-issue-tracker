using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tracker.Api.Data;
using Tracker.Api.Models;

namespace Tracker.Api.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = "Admin")]
public class AuditLogsController : ControllerBase
{
    private readonly TrackerDbContext _db;

    public AuditLogsController(TrackerDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IReadOnlyList<AuditLogResponse>>> GetAuditLogs(CancellationToken cancellationToken)
    {
        var logs = await _db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAtUtc)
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
