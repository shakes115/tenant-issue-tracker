namespace Tracker.Api.Data;

/// <summary>
/// Temporary Week 1 tenant resolver reading X-Tenant-Id from the HTTP request header.
/// Replaced in Week 2 with signed JWT claim resolution so callers cannot spoof TenantId.
/// </summary>
public class HeaderTenantContext : ITenantContext
{
    private const string TenantIdHeaderName = "X-Tenant-Id";
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HeaderTenantContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? TenantId
    {
        get
        {
            var headers = _httpContextAccessor.HttpContext?.Request.Headers;
            if (headers is not null
                && headers.TryGetValue(TenantIdHeaderName, out var headerValues)
                && headerValues.Count == 1
                && Guid.TryParse(headerValues[0], out var tenantId))
            {
                return tenantId;
            }

            return null;
        }
    }
}
