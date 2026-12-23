using System.Security.Claims;
using Tracker.Api.Data;

namespace Tracker.Api.Services;

public static class AuditActions
{
    public const string IssueStatusChanged = "IssueStatusChanged";
    public const string UserRoleChanged = "UserRoleChanged";
    public const string LoginFailed = "LoginFailed";
}

public interface IAuditLogger
{
    void Stage(
        ClaimsPrincipal actor,
        string action,
        string targetType,
        string targetId);

    void StageForTenant(
        Guid tenantId,
        Guid? actorUserId,
        string action,
        string targetType,
        string targetId);
}

/// <summary>
/// Stages append-only AuditLog rows on the current TrackerDbContext without calling SaveChangesAsync,
/// so the business mutation and its audit entry commit or roll back atomically in one transaction.
/// </summary>
public sealed class AuditLogger : IAuditLogger
{
    private readonly TrackerDbContext _db;
    private readonly ITenantContext _tenantContext;

    public AuditLogger(TrackerDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public void Stage(
        ClaimsPrincipal actor,
        string action,
        string targetType,
        string targetId)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new InvalidOperationException("Cannot record an authenticated audit log without an active TenantId.");

        var rawActorId = actor.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid? actorUserId = Guid.TryParse(rawActorId, out var parsed) ? parsed : null;

        StageForTenant(tenantId, actorUserId, action, targetType, targetId);
    }

    public void StageForTenant(
        Guid tenantId,
        Guid? actorUserId,
        string action,
        string targetType,
        string targetId)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ActorUserId = actorUserId,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            CreatedAtUtc = DateTime.UtcNow
        });
    }
}
