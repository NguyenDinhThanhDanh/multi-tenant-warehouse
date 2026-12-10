using Warehouse.Domain.Tenants;

namespace Warehouse.Domain.Common;

/// <summary>
/// Marks an entity as belonging to exactly one tenant.
/// Infrastructure uses this marker to filter every query and guard every write,
/// so application code never has to handle tenant isolation itself.
/// </summary>
public interface ITenantOwned
{
    TenantId TenantId { get; }
}
