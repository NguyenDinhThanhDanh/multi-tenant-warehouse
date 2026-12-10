using Microsoft.Extensions.DependencyInjection;
using Warehouse.Application.Products;
using Warehouse.Application.StockMovements;

namespace Warehouse.Application;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        /// <summary>Registers the application use cases.</summary>
        public IServiceCollection AddApplication()
        {
            services.AddScoped<CreateProductHandler>();
            services.AddScoped<GetProductHandler>();
            services.AddScoped<ListProductsHandler>();
            services.AddScoped<ReceiveStockHandler>();
            services.AddScoped<ShipStockHandler>();
            services.AddScoped<GetLowStockProductsHandler>();
            services.AddScoped<ListStockMovementsHandler>();

            return services;
        }
    }
}
