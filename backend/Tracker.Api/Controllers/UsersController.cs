using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tracker.Api.Auth;
using Tracker.Api.Data;
using Tracker.Api.Models;

namespace Tracker.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly TrackerDbContext _db;
    private readonly ITenantContext _tenantContext;

    public UsersController(TrackerDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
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

        user.Role = request.Role;
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new UserResponse(user.Id, user.TenantId, user.Email, user.Role));
    }
}
