using Microsoft.EntityFrameworkCore;
using Tracker.Api.Data;

namespace Tracker.Tests;

public class AuditLogAppendOnlyTests
{
    private sealed class FixedTenantContext(Guid? tenantId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
    }

    private static TrackerDbContext CreateContext(Guid tenantId)
    {
        var options = new DbContextOptionsBuilder<TrackerDbContext>()
            .UseSqlServer("Server=localhost;Database=UnitTestUnused;")
            .Options;

        return new TrackerDbContext(options, new FixedTenantContext(tenantId));
    }

    [Fact]
    public void SaveChanges_Throws_WhenAuditLogIsModified()
    {
        var tenantId = Guid.NewGuid();
        using var db = CreateContext(tenantId);

        var log = new AuditLog { Id = Guid.NewGuid(), TenantId = tenantId, Action = "IssueStatusChanged" };
        db.Attach(log);
        log.Action = "Tampered";

        var ex = Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        Assert.Contains("append-only", ex.Message);
    }

    [Fact]
    public async Task SaveChangesAsync_Throws_WhenAuditLogIsModified()
    {
        var tenantId = Guid.NewGuid();
        await using var db = CreateContext(tenantId);

        var log = new AuditLog { Id = Guid.NewGuid(), TenantId = tenantId, Action = "RoleChanged" };
        db.Attach(log);
        log.Action = "Tampered";

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        Assert.Contains("append-only", ex.Message);
    }

    [Fact]
    public void SaveChanges_Throws_WhenAuditLogIsDeleted()
    {
        var tenantId = Guid.NewGuid();
        using var db = CreateContext(tenantId);

        var log = new AuditLog { Id = Guid.NewGuid(), TenantId = tenantId, Action = "LoginFailed" };
        db.Attach(log);
        db.AuditLogs.Remove(log);

        var ex = Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        Assert.Contains("append-only", ex.Message);
    }

    [Fact]
    public async Task SaveChangesAsync_Throws_WhenAuditLogIsDeleted()
    {
        var tenantId = Guid.NewGuid();
        await using var db = CreateContext(tenantId);

        var log = new AuditLog { Id = Guid.NewGuid(), TenantId = tenantId, Action = "LoginFailed" };
        db.Attach(log);
        db.AuditLogs.Remove(log);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        Assert.Contains("append-only", ex.Message);
    }
}
