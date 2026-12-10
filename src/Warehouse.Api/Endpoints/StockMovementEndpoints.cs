using Microsoft.AspNetCore.Http.HttpResults;
using Warehouse.Api.Tenancy;
using Warehouse.Application.Common;
using Warehouse.Application.StockMovements;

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

            movements.MapGet("/", ListAsync);

            return app;
        }
    }

    private static async Task<Ok<PagedResult<StockMovementResponse>>> ListAsync(
        ListStockMovementsHandler handler,
        CancellationToken cancellationToken,
        Guid? productId = null,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize) =>
        TypedResults.Ok(await handler.HandleAsync(
            new ListStockMovementsQuery(productId, new PageRequest(page, pageSize)), cancellationToken));
}
