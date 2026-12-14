using Microsoft.AspNetCore.Http.HttpResults;
using Warehouse.Api.Tenancy;
using Warehouse.Application.Common;
using Warehouse.Application.Products;

namespace Warehouse.Api.Endpoints;

internal static class StockMovementEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapStockMovementEndpoints()
        {
            var movements = app.MapGroup("/api/stock-movements")
                .WithTags("Stock movements")
                .RequireTenant();

            // One product's movements live at GET /api/products/{id}/movements.
            movements.MapGet("/", ListAsync);

            return app;
        }
    }

    private static async Task<Ok<PagedResult<StockMovementResponse>>> ListAsync(
        ListAllStockMovementsHandler handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize) =>
        TypedResults.Ok(await handler.HandleAsync(
            new ListAllStockMovementsQuery(new PageRequest(page, pageSize)), cancellationToken));
}
