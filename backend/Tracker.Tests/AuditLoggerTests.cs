using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tracker.Api.Data;
using Tracker.Api.Services;

namespace Tracker.Tests;

public class AuditLoggerTests
{
    private sealed class FixedTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
    }

    private static TrackerDbContext CreateContext(Guid? tenantId)
    {
        var options = new DbContextOptionsBuilder<TrackerDbContext>()
            .UseSqlServer("Server=localhost;Database=UnitTestUnused;")
            .Options;

        return new TrackerDbContext(options, new FixedTenantContext(tenantId));
    }

    [Fact]
    public void Stage_AddsAuditLogToChangeTracker_WithTenantAndActorFromClaims()
    {
        var tenantId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        using var db = CreateContext(tenantId);
        var sut = new AuditLogger(db, new FixedTenantContext(tenantId));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, actorId.ToString())],
            authenticationType: "Bearer"));

        sut.Stage(principal, AuditActions.IssueStatusChanged, "Issue", "abc:Open->InProgress");

        var entry = Assert.Single(db.ChangeTracker.Entries<AuditLog>());
        Assert.Equal(EntityState.Added, entry.State);
        Assert.Equal(tenantId, entry.Entity.TenantId);
        Assert.Equal(actorId, entry.Entity.ActorUserId);
        Assert.Equal("IssueStatusChanged", entry.Entity.Action);
        Assert.Equal("Issue", entry.Entity.TargetType);
        Assert.Equal("abc:Open->InProgress", entry.Entity.TargetId);
    }

    [Fact]
    public void Stage_Throws_WhenTenantIdIsNull()
    {
        using var db = CreateContext(null);
        var sut = new AuditLogger(db, new FixedTenantContext(null));

        Assert.Throws<InvalidOperationException>(() =>
            sut.Stage(new ClaimsPrincipal(), AuditActions.UserRoleChanged, "User", "id:Reporter->Admin"));
    }

    [Fact]
    public void StageForTenant_AllowsNullActorUserId_ForFailedLogins()
    {
        var tenantId = Guid.NewGuid();
        using var db = CreateContext(null);
        var sut = new AuditLogger(db, new FixedTenantContext(null));

        sut.StageForTenant(tenantId, actorUserId: null, AuditActions.LoginFailed, "Auth", "unknown@acme.test");

        var entry = Assert.Single(db.ChangeTracker.Entries<AuditLog>());
        Assert.Equal(EntityState.Added, entry.State);
        Assert.Equal(tenantId, entry.Entity.TenantId);
        Assert.Null(entry.Entity.ActorUserId);
        Assert.Equal("LoginFailed", entry.Entity.Action);
        Assert.Equal("Auth", entry.Entity.TargetType);
        Assert.Equal("unknown@acme.test", entry.Entity.TargetId);
    }
}
