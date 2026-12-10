using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Warehouse.Application.Common;
using Warehouse.Application.Products;
using Warehouse.Application.StockMovements;
using Warehouse.Application.Tenancy;
using Warehouse.Infrastructure.Persistence;
using Warehouse.Infrastructure.Persistence.Repositories;
using Warehouse.Infrastructure.Tenancy;

namespace Warehouse.Infrastructure;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        /// <summary>Registers persistence and tenancy.</summary>
        public IServiceCollection AddInfrastructure(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("Warehouse")
                ?? throw new InvalidOperationException("Connection string 'Warehouse' is not configured.");

            // Persistence: one DbContext per scope (per request, or per unit of work in a background job).
            services.AddDbContext<WarehouseDbContext>(options => options.UseNpgsql(connectionString));
            services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<WarehouseDbContext>());
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IStockMovementRepository, StockMovementRepository>();

            // Tenancy
            services.AddMemoryCache();
            services.AddScoped<TenantContext>();
            services.AddScoped<ITenantContext>(provider => provider.GetRequiredService<TenantContext>());
            services.AddScoped<ITenantStore, TenantStore>();

            services.AddSingleton(TimeProvider.System);

            return services;
        }
    }
}
