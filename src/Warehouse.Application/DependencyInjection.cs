using Microsoft.Extensions.DependencyInjection;
using Warehouse.Application.Products;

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
            services.AddScoped<ListStockMovementsHandler>();
            services.AddScoped<ReceiveStockHandler>();
            services.AddScoped<ShipStockHandler>();

            return services;
        }
    }
}
