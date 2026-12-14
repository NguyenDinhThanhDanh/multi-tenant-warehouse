using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Warehouse.Domain.Tenants;
using Warehouse.Infrastructure.Persistence;
using Warehouse.Infrastructure.Tenancy;

namespace Warehouse.Infrastructure.Tests.Support;

/// <summary>
/// A real relational database (SQLite in memory) with two tenants. It lives as long as the connection stays open.
/// </summary>
internal sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public Tenant Contoso { get; } = Tenant.Create("contoso", "Contoso Ltd.");

    public Tenant Fabrikam { get; } = Tenant.Create("fabrikam", "Fabrikam Inc.");

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await _connection.OpenAsync(cancellationToken);

        await using var dbContext = CreateDbContext(tenant: null);
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        dbContext.Tenants.AddRange(Contoso, Fabrikam);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>A context as one tenant would get it; <see langword="null"/> means no tenant resolved.</summary>
    public WarehouseDbContext CreateDbContext(Tenant? tenant, params IInterceptor[] interceptors)
    {
        var tenantContext = new TenantContext();
        if (tenant is not null)
        {
            tenantContext.SetTenant(tenant.Id);
        }

        var options = new DbContextOptionsBuilder<WarehouseDbContext>()
            .UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteModelCustomizer>()
            .AddInterceptors(interceptors)
            .Options;

        return new WarehouseDbContext(options, tenantContext);
    }

    /// <summary>Points the app's real service registrations at this database instead of PostgreSQL.</summary>
    public void ReplaceDatabaseIn(IServiceCollection services)
    {
        services.RemoveAll<DbContextOptions<WarehouseDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<WarehouseDbContext>>();
        services.AddDbContext<WarehouseDbContext>(options => options
            .UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteModelCustomizer>());
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
