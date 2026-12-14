using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Warehouse.Application.Common;
using Warehouse.Application.Tenancy;
using Warehouse.Domain.Common;
using Warehouse.Domain.Products;
using Warehouse.Domain.Tenants;
using Warehouse.Infrastructure.Persistence.Converters;

namespace Warehouse.Infrastructure.Persistence;

/// <summary>
/// One database shared by all tenants. Each tenant-owned row carries a <see cref="TenantId"/> column, and:
/// <list type="bullet">
///   <item>every query on an <see cref="ITenantOwned"/> entity is filtered to the current tenant;</item>
///   <item>every insert, update or delete of an <see cref="ITenantOwned"/> entity is checked against the current tenant.</item>
/// </list>
/// </summary>
public sealed class WarehouseDbContext(DbContextOptions<WarehouseDbContext> options, ITenantContext tenantContext)
    : DbContext(options), IUnitOfWork
{
    /// <summary>Name of the query filter that isolates tenants. Bypass it only on purpose, with IgnoreQueryFilters.</summary>
    public const string TenantFilter = nameof(TenantFilter);

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    // Read on every query, so the filter always uses the tenant of the current scope.
    private TenantId CurrentTenantId => tenantContext.TenantId;

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureChangesBelongToCurrentTenant();

        try
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw ToConcurrencyConflict(exception);
        }
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnsureChangesBelongToCurrentTenant();

        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw ToConcurrencyConflict(exception);
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<TenantId>().HaveConversion<TenantIdConverter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WarehouseDbContext).Assembly);
        ApplyTenantFilters(modelBuilder);
    }

    private void ApplyTenantFilters(ModelBuilder modelBuilder)
    {
        var applyFilter = typeof(WarehouseDbContext)
            .GetMethod(nameof(ApplyTenantFilter), BindingFlags.NonPublic | BindingFlags.Instance)!;

        var tenantOwnedTypes = modelBuilder.Model.GetEntityTypes()
            .Select(entityType => entityType.ClrType)
            .Where(type => type.IsAssignableTo(typeof(ITenantOwned)));

        foreach (var type in tenantOwnedTypes)
        {
            applyFilter.MakeGenericMethod(type).Invoke(this, [modelBuilder]);
        }
    }

    private void ApplyTenantFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantOwned =>
        modelBuilder.Entity<TEntity>()
            .HasQueryFilter(TenantFilter, entity => entity.TenantId == CurrentTenantId);

    /// <summary>
    /// Another request saved the same row first, so nothing was written. The tracked entities hold stale values:
    /// forget them all, so a retry in this same scope reloads fresh rows instead of getting the stale copies back.
    /// </summary>
    private ConcurrencyConflictException ToConcurrencyConflict(DbUpdateConcurrencyException exception)
    {
        ChangeTracker.Clear();
        return new ConcurrencyConflictException(
            "The data was changed by another request at the same time. Please try again.", exception);
    }

    private void EnsureChangesBelongToCurrentTenant()
    {
        var foreignEntry = ChangeTracker.Entries<ITenantOwned>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .FirstOrDefault(entry => entry.Entity.TenantId != CurrentTenantId);

        if (foreignEntry is not null)
        {
            throw new InvalidOperationException(
                $"Refusing to save {foreignEntry.Metadata.ClrType.Name}: it does not belong to the current tenant.");
        }
    }
}
