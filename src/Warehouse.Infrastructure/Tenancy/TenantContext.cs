using Warehouse.Application.Tenancy;
using Warehouse.Domain.Tenants;

namespace Warehouse.Infrastructure.Tenancy;

/// <summary>
/// Scoped holder of the current tenant. The host sets it once per request; everything else only reads it.
/// Reading it before a tenant is set throws, so a forgotten tenant fails closed instead of leaking data.
/// </summary>
public sealed class TenantContext : ITenantContext
{
    private TenantId? _tenantId;

    public TenantId TenantId =>
        _tenantId ?? throw new InvalidOperationException("No tenant has been resolved for the current scope.");

    public void SetTenant(TenantId tenantId)
    {
        if (_tenantId is not null && _tenantId != tenantId)
        {
            throw new InvalidOperationException("The tenant of a scope cannot be changed once it is set.");
        }

        _tenantId = tenantId;
    }
}
