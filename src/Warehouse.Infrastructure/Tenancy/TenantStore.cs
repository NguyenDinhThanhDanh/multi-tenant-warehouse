using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Warehouse.Application.Tenancy;
using Warehouse.Infrastructure.Persistence;

namespace Warehouse.Infrastructure.Tenancy;

/// <summary>
/// Reads tenants from the database and caches them briefly, because every request needs one.
/// A deactivated tenant can keep working for up to <see cref="CacheDuration"/>.
/// </summary>
internal sealed class TenantStore(WarehouseDbContext dbContext, IMemoryCache cache) : ITenantStore
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public async Task<TenantInfo?> FindActiveAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var normalized = identifier.Trim().ToLowerInvariant();
        var cacheKey = $"tenant:{normalized}";

        if (cache.TryGetValue(cacheKey, out TenantInfo? cached))
        {
            return cached;
        }

        var tenant = await dbContext.Tenants
            .AsNoTracking()
            .Where(t => t.Identifier == normalized && t.IsActive)
            .Select(t => new TenantInfo(t.Id, t.Identifier, t.Name))
            .SingleOrDefaultAsync(cancellationToken);

        if (tenant is not null)
        {
            cache.Set(cacheKey, tenant, CacheDuration);
        }

        return tenant;
    }
}
