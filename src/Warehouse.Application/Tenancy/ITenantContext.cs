using Warehouse.Domain.Tenants;

namespace Warehouse.Application.Tenancy;

/// <summary>
/// The tenant the current operation runs for. It is resolved once per request, before any use case runs.
/// </summary>
public interface ITenantContext
{
    /// <exception cref="InvalidOperationException">No tenant has been resolved for the current scope.</exception>
    TenantId TenantId { get; }
}
