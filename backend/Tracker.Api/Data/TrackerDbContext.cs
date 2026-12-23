using Microsoft.EntityFrameworkCore;

namespace Tracker.Api.Data;

public class TrackerDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public TrackerDbContext(
        DbContextOptions<TrackerDbContext> options,
        ITenantContext tenantContext) : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Issue> Issues => Set<Issue>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => new { u.TenantId, u.Email })
            .IsUnique();

        modelBuilder.Entity<Issue>()
            .HasIndex(i => new { i.TenantId, i.Status });

        modelBuilder.Entity<AuditLog>()
            .HasIndex(a => new { a.TenantId, a.CreatedAtUtc });

        modelBuilder.Entity<User>()
            .HasQueryFilter(u => _tenantContext.TenantId != null && u.TenantId == _tenantContext.TenantId);

        modelBuilder.Entity<Issue>()
            .HasQueryFilter(i => _tenantContext.TenantId != null && i.TenantId == _tenantContext.TenantId);

        modelBuilder.Entity<AuditLog>()
            .HasQueryFilter(a => _tenantContext.TenantId != null && a.TenantId == _tenantContext.TenantId);
    }

    public override int SaveChanges()
    {
        BlockAuditLogMutations();
        return base.SaveChanges();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        BlockAuditLogMutations();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        BlockAuditLogMutations();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        BlockAuditLogMutations();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void BlockAuditLogMutations()
    {
        var mutated = ChangeTracker.Entries<AuditLog>()
            .Any(e => e.State is EntityState.Modified or EntityState.Deleted);

        if (mutated)
        {
            throw new InvalidOperationException("AuditLogs are append-only and cannot be updated or deleted.");
        }
    }
}
