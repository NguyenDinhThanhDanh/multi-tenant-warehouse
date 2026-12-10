using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Warehouse.Application.Products;
using Warehouse.Application.Tenancy;
using Warehouse.Infrastructure.Tenancy;

namespace Warehouse.Infrastructure.BackgroundJobs;

/// <summary>
/// Periodically reports products that are low on stock, for every active tenant.
/// <para>
/// A hosted service is a <b>singleton</b> that lives as long as the app, but <see cref="Persistence.WarehouseDbContext"/>
/// is <b>scoped</b>: short-lived, not thread-safe, and tied to one tenant. So the service never injects it.
/// It creates its own scope for each unit of work instead, exactly like ASP.NET Core does for each request.
/// </para>
/// </summary>
internal sealed partial class LowStockMonitor(
    IServiceScopeFactory scopeFactory,
    IOptions<LowStockMonitorOptions> options,
    ILogger<LowStockMonitor> logger) : BackgroundService
{
    private readonly LowStockMonitorOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(_options.Interval);

        do
        {
            try
            {
                await CheckAllTenantsAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // An unhandled exception here would stop the whole application, so log it and try again next tick.
                LogRunFailed(logger, exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal async Task CheckAllTenantsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<TenantInfo> tenants;
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            tenants = await scope.ServiceProvider.GetRequiredService<ITenantStore>().ListActiveAsync(cancellationToken);
        }

        foreach (var tenant in tenants)
        {
            try
            {
                await CheckTenantAsync(tenant, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // One failing tenant must not stop the others.
                LogTenantFailed(logger, exception, tenant.Identifier);
            }
        }
    }

    private async Task CheckTenantAsync(TenantInfo tenant, CancellationToken cancellationToken)
    {
        // A fresh scope per tenant: its own DbContext and its own TenantContext.
        // There is no HTTP request here, so the job sets the tenant itself; the query filters then apply as usual.
        await using var scope = scopeFactory.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().SetTenant(tenant.Id);

        using var logScope = logger.BeginScope(new Dictionary<string, object> { ["Tenant"] = tenant.Identifier });

        var handler = scope.ServiceProvider.GetRequiredService<GetLowStockProductsHandler>();
        var lowStock = await handler.HandleAsync(new GetLowStockProductsQuery(_options.Threshold), cancellationToken);

        foreach (var product in lowStock)
        {
            LogLowStock(logger, tenant.Identifier, product.Sku, product.QuantityOnHand);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Low stock for tenant {Tenant}: {Sku} has {QuantityOnHand} unit(s) left")]
    private static partial void LogLowStock(ILogger logger, string tenant, string sku, int quantityOnHand);

    [LoggerMessage(Level = LogLevel.Error, Message = "Low-stock check failed for tenant {Tenant}")]
    private static partial void LogTenantFailed(ILogger logger, Exception exception, string tenant);

    [LoggerMessage(Level = LogLevel.Error, Message = "Low-stock check run failed")]
    private static partial void LogRunFailed(ILogger logger, Exception exception);
}
