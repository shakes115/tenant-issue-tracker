using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Tracker.Api.Data;

/// <summary>
/// Development-only idempotent seeder that inserts two tenants (Tenant A and Tenant B),
/// hashed demo accounts for Admin/Maintainer/Reporter roles, and one sample issue per tenant.
/// </summary>
public static class DevSeeder
{
    public static readonly Guid TenantAId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid TenantBId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public const string DemoPassword = "DemoPass123!";

    private static readonly Guid TenantAReporterId = Guid.Parse("11111111-aaaa-1111-1111-111111111111");
    private static readonly Guid TenantAMaintainerId = Guid.Parse("11111111-aaaa-2222-1111-111111111111");
    private static readonly Guid TenantAAdminId = Guid.Parse("11111111-aaaa-3333-1111-111111111111");

    private static readonly Guid TenantBReporterId = Guid.Parse("22222222-bbbb-1111-2222-222222222222");
    private static readonly Guid TenantBMaintainerId = Guid.Parse("22222222-bbbb-2222-2222-222222222222");
    private static readonly Guid TenantBAdminId = Guid.Parse("22222222-bbbb-3333-2222-222222222222");

    private static readonly Guid TenantAIssueId = Guid.Parse("aaaaaaaa-1111-1111-1111-111111111111");
    private static readonly Guid TenantBIssueId = Guid.Parse("bbbbbbbb-2222-2222-2222-222222222222");

    public static async Task SeedAsync(
        TrackerDbContext db,
        IPasswordHasher<User> passwordHasher,
        CancellationToken cancellationToken = default)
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

        var seedUsers = new[]
        {
            (Id: TenantAAdminId, TenantId: TenantAId, Email: "admin@acme.test", Role: "Admin"),
            (Id: TenantAMaintainerId, TenantId: TenantAId, Email: "maintainer@acme.test", Role: "Maintainer"),
            (Id: TenantAReporterId, TenantId: TenantAId, Email: "reporter@acme.test", Role: "Reporter"),
            (Id: TenantBAdminId, TenantId: TenantBId, Email: "admin@globex.test", Role: "Admin"),
            (Id: TenantBMaintainerId, TenantId: TenantBId, Email: "maintainer@globex.test", Role: "Maintainer"),
            (Id: TenantBReporterId, TenantId: TenantBId, Email: "reporter@globex.test", Role: "Reporter")
        };

        // IgnoreQueryFilters() is needed only during startup seeding because no HTTP request / tenant is active.
        foreach (var seed in seedUsers)
        {
            var normalizedEmail = seed.Email.ToLowerInvariant();
            var exists = await db.Users
                .IgnoreQueryFilters()
                .AnyAsync(u => u.TenantId == seed.TenantId && u.Email == normalizedEmail, cancellationToken);

            if (!exists)
            {
                var user = new User
                {
                    Id = seed.Id,
                    TenantId = seed.TenantId,
                    Email = normalizedEmail,
                    Role = seed.Role
                };
                user.PasswordHash = passwordHasher.HashPassword(user, DemoPassword);
                db.Users.Add(user);
            }
        }

        if (!await db.Issues.IgnoreQueryFilters().AnyAsync(i => i.Id == TenantAIssueId, cancellationToken))
        {
            db.Issues.Add(new Issue
            {
                Id = TenantAIssueId,
                TenantId = TenantAId,
                Title = "Tenant A: Login button unresponsive on Safari",
                Description = "Sample issue belonging strictly to Tenant A.",
                Status = "Open",
                CreatedByUserId = TenantAReporterId,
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
                CreatedByUserId = TenantBReporterId,
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
