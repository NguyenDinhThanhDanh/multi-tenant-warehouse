using Warehouse.Domain.Tenants;

namespace Warehouse.Application.Tenancy;

/// <summary>
/// Looks up tenants by their public identifier, for example while resolving the tenant of a request.
/// </summary>
public interface ITenantStore
{
    /// <returns>The active tenant with this identifier, or <see langword="null"/> when there is none.</returns>
    Task<TenantInfo?> FindActiveAsync(string identifier, CancellationToken cancellationToken = default);

    /// <summary>All active tenants, for work that runs for every tenant (background jobs).</summary>
    Task<IReadOnlyList<TenantInfo>> ListActiveAsync(CancellationToken cancellationToken = default);
}

public sealed record TenantInfo(TenantId Id, string Identifier, string Name);
