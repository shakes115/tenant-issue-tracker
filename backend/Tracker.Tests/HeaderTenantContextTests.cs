using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Tracker.Api.Data;

namespace Tracker.Tests;

public class HeaderTenantContextTests
{
    [Fact]
    public void TenantId_ReturnsParsedGuid_WhenSingleValidHeaderPresent()
    {
        var expectedTenantId = Guid.NewGuid();
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-Tenant-Id"] = expectedTenantId.ToString();

        var sut = new HeaderTenantContext(new HttpContextAccessor { HttpContext = httpContext });

        Assert.Equal(expectedTenantId, sut.TenantId);
    }

    [Fact]
    public void TenantId_ReturnsNull_WhenHeaderIsMissing()
    {
        var httpContext = new DefaultHttpContext();
        var sut = new HeaderTenantContext(new HttpContextAccessor { HttpContext = httpContext });

        Assert.Null(sut.TenantId);
    }

    [Fact]
    public void TenantId_ReturnsNull_WhenHeaderIsInvalidGuid()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-Tenant-Id"] = "not-a-guid";

        var sut = new HeaderTenantContext(new HttpContextAccessor { HttpContext = httpContext });

        Assert.Null(sut.TenantId);
    }

    [Fact]
    public void TenantId_ReturnsNull_WhenMultipleHeadersProvided()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-Tenant-Id"] = new StringValues(
            [Guid.NewGuid().ToString(), Guid.NewGuid().ToString()]);

        var sut = new HeaderTenantContext(new HttpContextAccessor { HttpContext = httpContext });

        Assert.Null(sut.TenantId);
    }

    [Fact]
    public void TenantId_ReturnsNull_WhenHttpContextIsNull()
    {
        var sut = new HeaderTenantContext(new HttpContextAccessor { HttpContext = null });

        Assert.Null(sut.TenantId);
    }
}
