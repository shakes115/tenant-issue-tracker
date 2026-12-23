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
[Route("api/users")]
[Authorize(Roles = "Admin")]
[EnableRateLimiting("api")]
public class UsersController : ControllerBase
{
    private readonly TrackerDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;

    public UsersController(
        TrackerDbContext db,
        ITenantContext tenantContext,
        IAuditLogger auditLogger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IReadOnlyList<UserResponse>>> GetUsers(CancellationToken cancellationToken)
    {
        var users = await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .Select(u => new UserResponse(u.Id, u.TenantId, u.Email, u.Role))
            .ToListAsync(cancellationToken);

        return Ok(users);
    }

    [HttpPatch("{id:guid}/role")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<UserResponse>> UpdateRole(
        Guid id,
        [FromBody] UpdateUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (!Roles.All.Contains(request.Role))
        {
            return Problem(
                title: "Invalid role",
                detail: $"Role must be one of: {string.Join(", ", Roles.All)}.",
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

        var user = await _db.Users
            .SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

        if (user is null || user.TenantId != tenantId.Value)
        {
            return Problem(
                title: "User not found",
                detail: "The requested user could not be found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        var oldRole = user.Role;
        user.Role = request.Role;

        _auditLogger.Stage(
            User,
            AuditActions.UserRoleChanged,
            "User",
            $"{user.Id}:{oldRole}->{user.Role}");

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new UserResponse(user.Id, user.TenantId, user.Email, user.Role));
    }
}
