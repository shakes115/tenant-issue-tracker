using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Tracker.Api.Auth;
using Tracker.Api.Contracts;
using Tracker.Api.Data;
using Tracker.Api.Models;
using Tracker.Api.Services;

namespace Tracker.Api.Controllers;

[ApiController]
[Route("api/issues")]
[Authorize]
[EnableRateLimiting("api")]
public class IssuesController : ControllerBase
{
    private readonly TrackerDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;

    public IssuesController(
        TrackerDbContext db,
        ITenantContext tenantContext,
        IAuditLogger auditLogger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
    }

    [HttpGet]
    [Authorize(Roles = "Reporter,Maintainer,Admin")]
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

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Reporter,Maintainer,Admin")]
    public async Task<ActionResult<IssueResponse>> GetIssueById(Guid id, CancellationToken cancellationToken)
    {
        var issue = await _db.Issues
            .AsNoTracking()
            .Where(i => i.Id == id)
            .Select(i => new IssueResponse(
                i.Id,
                i.TenantId,
                i.Title,
                i.Description,
                i.Status,
                i.CreatedByUserId,
                i.CreatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken);

        // Return 404 (not 403) when missing or owned by another tenant so callers cannot probe IDs.
        if (issue is null)
        {
            return Problem(
                title: "Issue not found",
                detail: "The requested issue could not be found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(issue);
    }

    [HttpPost]
    [Authorize(Roles = "Reporter,Maintainer,Admin")]
    public async Task<ActionResult<IssueResponse>> CreateIssue(
        [FromBody] CreateIssueRequest request,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId;
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (tenantId is null || !Guid.TryParse(rawUserId, out var userId))
        {
            return Problem(
                title: "Invalid authentication context",
                detail: "Authenticated user or tenant claim is missing.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var trimmedTitle = request.Title.Trim();
        var trimmedDescription = request.Description.Trim();
        if (trimmedTitle.Length < 3 || trimmedDescription.Length < 5)
        {
            return Problem(
                title: "Invalid issue payload",
                detail: "Title must be at least 3 non-whitespace characters and Description at least 5 non-whitespace characters.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        // Always derive TenantId and CreatedByUserId from verified JWT claims on the server.
        var issue = new Issue
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId.Value,
            Title = trimmedTitle,
            Description = trimmedDescription,
            Status = IssueStatuses.Open,
            CreatedByUserId = userId,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Issues.Add(issue);
        await _db.SaveChangesAsync(cancellationToken);

        var response = new IssueResponse(
            issue.Id,
            issue.TenantId,
            issue.Title,
            issue.Description,
            issue.Status,
            issue.CreatedByUserId,
            issue.CreatedAtUtc);

        return CreatedAtAction(nameof(GetIssueById), new { id = issue.Id }, response);
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Maintainer,Admin")]
    public async Task<ActionResult<IssueResponse>> UpdateStatus(
        Guid id,
        [FromBody] UpdateIssueStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!IssueStatuses.All.Contains(request.Status))
        {
            return Problem(
                title: "Invalid status",
                detail: $"Status must be one of: {string.Join(", ", IssueStatuses.All)}.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var tenantId = _tenantContext.TenantId;
        if (tenantId is null)
        {
            return Problem(
                title: "Invalid authentication context",
                detail: "Authenticated tenant claim is missing.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var issue = await _db.Issues
            .SingleOrDefaultAsync(i => i.Id == id, cancellationToken);

        if (issue is null || issue.TenantId != tenantId.Value)
        {
            return Problem(
                title: "Issue not found",
                detail: "The requested issue could not be found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        var oldStatus = issue.Status;
        issue.Status = request.Status;

        _auditLogger.Stage(
            User,
            AuditActions.IssueStatusChanged,
            "Issue",
            $"{issue.Id}:{oldStatus}->{issue.Status}");

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new IssueResponse(
            issue.Id,
            issue.TenantId,
            issue.Title,
            issue.Description,
            issue.Status,
            issue.CreatedByUserId,
            issue.CreatedAtUtc));
    }
}
