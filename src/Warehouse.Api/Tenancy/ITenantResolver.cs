namespace Warehouse.Api.Tenancy;

/// <summary>
/// Reads the tenant identifier from an incoming request.
/// Swap the implementation to move from a header to a subdomain or a token claim.
/// </summary>
public interface ITenantResolver
{
    /// <returns>The tenant identifier, or <see langword="null"/> when the request has none.</returns>
    string? ResolveIdentifier(HttpContext httpContext);
}
