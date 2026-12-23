using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tracker.Api.Data;
using Tracker.Api.Models;

namespace Tracker.Tests;

public class SecurityIntegrationTests
{
    private const string DemoPassword = "TestPassword123!";

    private sealed class TrackerTestFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = $"TrackerIntegrationTests-{Guid.NewGuid()}";

        public Guid TenantAId { get; } = Guid.Parse("11111111-1111-1111-1111-111111111111");
        public Guid TenantBId { get; } = Guid.Parse("22222222-2222-2222-2222-222222222222");

        public Guid TenantAAdminId { get; } = Guid.Parse("11111111-aaaa-3333-1111-111111111111");
        public Guid TenantAMaintainerId { get; } = Guid.Parse("11111111-aaaa-2222-1111-111111111111");
        public Guid TenantAReporterId { get; } = Guid.Parse("11111111-aaaa-1111-1111-111111111111");
        public Guid TenantBAdminId { get; } = Guid.Parse("22222222-bbbb-3333-2222-222222222222");

        public Guid TenantAIssueId { get; } = Guid.Parse("aaaaaaaa-1111-1111-1111-111111111111");
        public Guid TenantBIssueId { get; } = Guid.Parse("bbbbbbbb-2222-2222-2222-222222222222");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:Issuer", "TenantIssueTracker.Tests");
            builder.UseSetting("Jwt:Audience", "TenantIssueTracker.Tests.Web");
            builder.UseSetting("Jwt:SigningKey", "integration-test-signing-key-at-least-48-characters-long!");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<TrackerDbContext>>();
                services.RemoveAll<DbContextOptions>();
                services.RemoveAll<IDbContextOptionsConfiguration<TrackerDbContext>>();

                services.AddDbContext<TrackerDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));
            });
        }

        public async Task SeedAsync()
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

            db.Tenants.AddRange(
                new Tenant { Id = TenantAId, Name = "Tenant A (Acme Corp)", CreatedAtUtc = DateTime.UtcNow },
                new Tenant { Id = TenantBId, Name = "Tenant B (Globex Inc)", CreatedAtUtc = DateTime.UtcNow });

            var users = new[]
            {
                new User { Id = TenantAAdminId, TenantId = TenantAId, Email = "admin@acme.test", Role = "Admin" },
                new User { Id = TenantAMaintainerId, TenantId = TenantAId, Email = "maintainer@acme.test", Role = "Maintainer" },
                new User { Id = TenantAReporterId, TenantId = TenantAId, Email = "reporter@acme.test", Role = "Reporter" },
                new User { Id = TenantBAdminId, TenantId = TenantBId, Email = "admin@globex.test", Role = "Admin" }
            };

            foreach (var user in users)
            {
                user.PasswordHash = hasher.HashPassword(user, DemoPassword);
                db.Users.Add(user);
            }

            db.Issues.AddRange(
                new Issue
                {
                    Id = TenantAIssueId,
                    TenantId = TenantAId,
                    Title = "Tenant A issue",
                    Description = "Owned strictly by Tenant A.",
                    Status = "Open",
                    CreatedByUserId = TenantAReporterId,
                    CreatedAtUtc = DateTime.UtcNow
                },
                new Issue
                {
                    Id = TenantBIssueId,
                    TenantId = TenantBId,
                    Title = "Tenant B secret issue",
                    Description = "Owned strictly by Tenant B.",
                    Status = "Open",
                    CreatedByUserId = TenantBAdminId,
                    CreatedAtUtc = DateTime.UtcNow
                });

            await db.SaveChangesAsync();
        }
    }

    private static async Task<string> LoginAsync(HttpClient client, Guid tenantId, string email)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(tenantId, email, DemoPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(payload);
        Assert.False(string.IsNullOrWhiteSpace(payload!.AccessToken));
        return payload.AccessToken;
    }

    [Fact]
    public async Task CrossTenantReadIsolation_Returns404ForOtherTenantIssue_EvenWithSpoofedHeader()
    {
        await using var factory = new TrackerTestFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var tokenA = await LoginAsync(client, factory.TenantAId, "admin@acme.test");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/issues/{factory.TenantBIssueId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
        request.Headers.Add("X-Tenant-Id", factory.TenantBId.ToString());

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var listRequest = new HttpRequestMessage(HttpMethod.Get, "/api/issues");
        listRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
        listRequest.Headers.Add("X-Tenant-Id", factory.TenantBId.ToString());

        var listResponse = await client.SendAsync(listRequest);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var issues = await listResponse.Content.ReadFromJsonAsync<List<IssueResponse>>();
        Assert.NotNull(issues);
        Assert.Single(issues!);
        Assert.Equal(factory.TenantAId, issues![0].TenantId);
        Assert.Equal(factory.TenantAIssueId, issues[0].Id);
    }

    [Fact]
    public async Task CrossTenantWriteIsolation_IgnoresSpoofedTenantIdInBody_AndSavesUnderAuthenticatedTenant()
    {
        await using var factory = new TrackerTestFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var tokenA = await LoginAsync(client, factory.TenantAId, "reporter@acme.test");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);

        var spoofedJson = $$"""
            {
              "tenantId": "{{factory.TenantBId}}",
              "createdByUserId": "{{factory.TenantBAdminId}}",
              "title": "Spoofed tenant payload",
              "description": "Server must ignore client-supplied TenantId and use JWT claims."
            }
            """;

        using var content = new StringContent(spoofedJson, Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/api/issues", content);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<IssueResponse>();
        Assert.NotNull(created);
        Assert.Equal(factory.TenantAId, created!.TenantId);
        Assert.Equal(factory.TenantAReporterId, created.CreatedByUserId);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
        var saved = await db.Issues.IgnoreQueryFilters().SingleAsync(i => i.Id == created.Id);
        Assert.Equal(factory.TenantAId, saved.TenantId);
        Assert.Equal(factory.TenantAReporterId, saved.CreatedByUserId);
    }

    [Fact]
    public async Task RbacEnforcement_ReporterReceives403OnStatusUpdateAndAuditLogs()
    {
        await using var factory = new TrackerTestFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var reporterToken = await LoginAsync(client, factory.TenantAId, "reporter@acme.test");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reporterToken);

        var patchResponse = await client.PatchAsJsonAsync(
            $"/api/issues/{factory.TenantAIssueId}/status",
            new { status = "InProgress" });
        Assert.Equal(HttpStatusCode.Forbidden, patchResponse.StatusCode);

        var auditResponse = await client.GetAsync("/api/audit-logs");
        Assert.Equal(HttpStatusCode.Forbidden, auditResponse.StatusCode);

        var usersResponse = await client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Forbidden, usersResponse.StatusCode);
    }

    [Fact]
    public async Task UnauthenticatedAccess_Returns401OnProtectedIssuesEndpoint()
    {
        await using var factory = new TrackerTestFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/issues");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AppendOnlyAuditTrail_BlocksModificationAndDeletionInTrackerDbContext()
    {
        await using var factory = new TrackerTestFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        // Trigger a real audit log row through the HTTP pipeline.
        var maintainerToken = await LoginAsync(client, factory.TenantAId, "maintainer@acme.test");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", maintainerToken);

        var patchResponse = await client.PatchAsJsonAsync(
            $"/api/issues/{factory.TenantAIssueId}/status",
            new { status = "InProgress" });
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);

        // Attempt to modify the persisted AuditLog row directly via TrackerDbContext.
        using (var modifyScope = factory.Services.CreateScope())
        {
            var db = modifyScope.ServiceProvider.GetRequiredService<TrackerDbContext>();
            var log = await db.AuditLogs.IgnoreQueryFilters().SingleAsync();
            log.Action = "TamperedAction";

            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }

        // Attempt to delete the persisted AuditLog row directly via TrackerDbContext.
        using (var deleteScope = factory.Services.CreateScope())
        {
            var db = deleteScope.ServiceProvider.GetRequiredService<TrackerDbContext>();
            var log = await db.AuditLogs.IgnoreQueryFilters().SingleAsync();
            db.AuditLogs.Remove(log);

            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }

        // Verify Tenant B Admin still sees zero Tenant A audit logs.
        var tenantBToken = await LoginAsync(client, factory.TenantBId, "admin@globex.test");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tenantBToken);
        var tenantBLogs = await client.GetFromJsonAsync<List<AuditLogResponse>>("/api/audit-logs");
        Assert.NotNull(tenantBLogs);
        Assert.Empty(tenantBLogs!);
    }

    [Fact]
    public async Task InputValidation_Returns400ForDisallowedIssueStatus()
    {
        await using var factory = new TrackerTestFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var maintainerToken = await LoginAsync(client, factory.TenantAId, "maintainer@acme.test");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", maintainerToken);

        var response = await client.PatchAsJsonAsync(
            $"/api/issues/{factory.TenantAIssueId}/status",
            new { status = "Deleted" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CrossTenantStatusMutation_Returns404AndLeavesOtherTenantIssueUnchanged()
    {
        await using var factory = new TrackerTestFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var adminAToken = await LoginAsync(client, factory.TenantAId, "admin@acme.test");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAToken);

        var response = await client.PatchAsJsonAsync(
            $"/api/issues/{factory.TenantBIssueId}/status",
            new { status = "Closed" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
        var tenantBIssue = await db.Issues.IgnoreQueryFilters().SingleAsync(i => i.Id == factory.TenantBIssueId);
        Assert.Equal("Open", tenantBIssue.Status);
    }
}
