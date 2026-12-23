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
}
