using Microsoft.EntityFrameworkCore;

namespace Tracker.Api.Data;

/// <summary>
/// Development-only idempotent seeder that inserts two tenants (Tenant A and Tenant B)
/// and one sample issue under each so tenant isolation can be verified immediately.
/// </summary>
public static class DevSeeder
{
    public static readonly Guid TenantAId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid TenantBId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid TenantASeedUserId = Guid.Parse("11111111-aaaa-1111-1111-111111111111");
    private static readonly Guid TenantBSeedUserId = Guid.Parse("22222222-bbbb-2222-2222-222222222222");

    private static readonly Guid TenantAIssueId = Guid.Parse("aaaaaaaa-1111-1111-1111-111111111111");
    private static readonly Guid TenantBIssueId = Guid.Parse("bbbbbbbb-2222-2222-2222-222222222222");

    public static async Task SeedAsync(TrackerDbContext db, CancellationToken cancellationToken = default)
    {
        if (!await db.Tenants.AnyAsync(t => t.Id == TenantAId, cancellationToken))
        {
            db.Tenants.Add(new Tenant
            {
                Id = TenantAId,
                Name = "Tenant A (Acme Corp)",
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        if (!await db.Tenants.AnyAsync(t => t.Id == TenantBId, cancellationToken))
        {
            db.Tenants.Add(new Tenant
            {
                Id = TenantBId,
                Name = "Tenant B (Globex Inc)",
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        // IgnoreQueryFilters() is needed only during startup seeding because no HTTP request / tenant is active.
        if (!await db.Issues.IgnoreQueryFilters().AnyAsync(i => i.Id == TenantAIssueId, cancellationToken))
        {
            db.Issues.Add(new Issue
            {
                Id = TenantAIssueId,
                TenantId = TenantAId,
                Title = "Tenant A: Login button unresponsive on Safari",
                Description = "Sample issue belonging strictly to Tenant A.",
                Status = "Open",
                CreatedByUserId = TenantASeedUserId,
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        if (!await db.Issues.IgnoreQueryFilters().AnyAsync(i => i.Id == TenantBIssueId, cancellationToken))
        {
            db.Issues.Add(new Issue
            {
                Id = TenantBIssueId,
                TenantId = TenantBId,
                Title = "Tenant B: Billing export CSV missing header row",
                Description = "Sample issue belonging strictly to Tenant B.",
                Status = "Open",
                CreatedByUserId = TenantBSeedUserId,
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
