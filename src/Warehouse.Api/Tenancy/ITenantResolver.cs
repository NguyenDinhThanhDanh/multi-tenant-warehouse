namespace Warehouse.Api.Tenancy;

/// <summary>
/// Reads the tenant identifier from an incoming request.
/// The default implementation uses a token claim; swap it to support, for example, subdomains.
/// </summary>
public interface ITenantResolver
{
    /// <returns>The tenant identifier, or <see langword="null"/> when the request has none.</returns>
    string? ResolveIdentifier(HttpContext httpContext);
}
