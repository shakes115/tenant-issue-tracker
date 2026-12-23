using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tracker.Api.Data;
using Tracker.Api.Models;

namespace Tracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IssuesController : ControllerBase
{
    private readonly TrackerDbContext _db;

    public IssuesController(TrackerDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IssueResponse>>> GetIssues(CancellationToken cancellationToken)
    {
        var issues = await _db.Issues
            .AsNoTracking()
            .OrderByDescending(i => i.CreatedAtUtc)
            .Select(i => new IssueResponse(
                i.Id,
                i.TenantId,
                i.Title,
                i.Description,
                i.Status,
                i.CreatedByUserId,
                i.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(issues);
    }
}
