using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tracker.Api.Data;

namespace Tracker.Tests;

public class OpenApiSwaggerTests
{
    private sealed class DevelopmentSwaggerFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = $"SwaggerTests-{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Jwt:Issuer", "TenantIssueTracker.Tests");
            builder.UseSetting("Jwt:Audience", "TenantIssueTracker.Tests.Web");
            builder.UseSetting("Jwt:SigningKey", "swagger-test-signing-key-at-least-48-characters-long!");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<TrackerDbContext>>();
                services.RemoveAll<DbContextOptions>();
                services.RemoveAll<IDbContextOptionsConfiguration<TrackerDbContext>>();

                services.AddDbContext<TrackerDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));
            });
        }
    }

    [Fact]
    public async Task OpenApiDocument_ExposesHttpBearerScheme_AndProtectsApiEndpoints()
    {
        await using var factory = new DevelopmentSwaggerFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;

        var bearer = root
            .GetProperty("components")
            .GetProperty("securitySchemes")
            .GetProperty("Bearer");

        Assert.Equal("http", bearer.GetProperty("type").GetString());
        Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());
        Assert.Equal("JWT", bearer.GetProperty("bearerFormat").GetString());

        var issuesGet = root
            .GetProperty("paths")
            .GetProperty("/api/issues")
            .GetProperty("get");
        Assert.True(issuesGet.TryGetProperty("security", out var issuesSecurity));
        Assert.True(issuesSecurity.GetArrayLength() > 0);

        var loginPost = root
            .GetProperty("paths")
            .GetProperty("/api/auth/login")
            .GetProperty("post");
        Assert.False(loginPost.TryGetProperty("security", out _));
    }

    [Fact]
    public async Task SwaggerUi_ReturnsOkInDevelopment()
    {
        await using var factory = new DevelopmentSwaggerFactory();
        using var client = factory.CreateClient();

        var htmlResponse = await client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, htmlResponse.StatusCode);
        var html = await htmlResponse.Content.ReadAsStringAsync();
        Assert.Contains("Swagger UI", html);

        var jsResponse = await client.GetAsync("/swagger/index.js");
        Assert.Equal(HttpStatusCode.OK, jsResponse.StatusCode);
        var js = await jsResponse.Content.ReadAsStringAsync();
        Assert.Contains("/openapi/v1.json", js);
    }
}
