namespace Warehouse.Api.Tenancy;

/// <summary>
/// Takes the tenant from the <c>X-Tenant</c> header. Simple to start with; once authentication
/// is added, resolve the tenant from a token claim so a caller cannot pick any tenant.
/// </summary>
internal sealed class HeaderTenantResolver : ITenantResolver
{
    public const string HeaderName = "X-Tenant";

    public string? ResolveIdentifier(HttpContext httpContext)
    {
        string? identifier = httpContext.Request.Headers[HeaderName];
        return string.IsNullOrWhiteSpace(identifier) ? null : identifier;
    }
}
