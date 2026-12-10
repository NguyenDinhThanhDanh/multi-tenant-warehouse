using System.Security.Claims;
using Microsoft.Extensions.Options;

namespace Warehouse.Api.Tenancy;

/// <summary>
/// Takes the tenant from a claim of the authenticated user. The identity provider signs the token,
/// so callers cannot choose another company's tenant.
/// </summary>
internal sealed class ClaimTenantResolver(IOptions<TenancyOptions> options) : ITenantResolver
{
    private readonly string _claimType = options.Value.ClaimType;

    public string? ResolveIdentifier(HttpContext httpContext)
    {
        var identifier = httpContext.User.FindFirstValue(_claimType);
        return string.IsNullOrWhiteSpace(identifier) ? null : identifier;
    }
}
