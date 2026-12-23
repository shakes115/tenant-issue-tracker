using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Tracker.Api.Auth;

namespace Tracker.Tests;

public class JwtTenantContextTests
{
    [Fact]
    public void TenantId_ReturnsParsedGuid_WhenValidTenantIdClaimPresent()
    {
        var expectedTenantId = Guid.NewGuid();
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("tenant_id", expectedTenantId.ToString())],
                authenticationType: "Bearer"))
        };

        var sut = new JwtTenantContext(new HttpContextAccessor { HttpContext = httpContext });

        Assert.Equal(expectedTenantId, sut.TenantId);
    }

    [Fact]
    public void TenantId_ReturnsNull_WhenClaimIsMissing()
    {
        var httpContext = new DefaultHttpContext();
        var sut = new JwtTenantContext(new HttpContextAccessor { HttpContext = httpContext });

        Assert.Null(sut.TenantId);
    }

    [Fact]
    public void TenantId_ReturnsNull_WhenOnlySpoofedHeaderIsSent()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-Tenant-Id"] = Guid.NewGuid().ToString();

        var sut = new JwtTenantContext(new HttpContextAccessor { HttpContext = httpContext });

        Assert.Null(sut.TenantId);
    }

    [Fact]
    public void TenantId_ReturnsNull_WhenClaimIsInvalidGuid()
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("tenant_id", "not-a-guid")],
                authenticationType: "Bearer"))
        };

        var sut = new JwtTenantContext(new HttpContextAccessor { HttpContext = httpContext });

        Assert.Null(sut.TenantId);
    }

    [Fact]
    public void TenantId_ReturnsNull_WhenHttpContextIsNull()
    {
        var sut = new JwtTenantContext(new HttpContextAccessor { HttpContext = null });

        Assert.Null(sut.TenantId);
    }
}
