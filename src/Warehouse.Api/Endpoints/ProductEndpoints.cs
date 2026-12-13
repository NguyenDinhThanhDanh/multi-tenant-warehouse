using Microsoft.AspNetCore.Http.HttpResults;
using Warehouse.Api.Security;
using Warehouse.Api.Tenancy;
using Warehouse.Application.Common;
using Warehouse.Application.Products;

namespace Warehouse.Api.Endpoints;

internal static class ProductEndpoints
{
    private const string GetProductRoute = "GetProduct";

    extension(IEndpointRouteBuilder app)
    {
        public IEndpointRouteBuilder MapProductEndpoints()
        {
            var products = app.MapGroup("/api/products")
                .WithTags("Products")
                .RequireTenant();

            products.MapPost("/", CreateAsync).RequireAuthorization(Policies.ManageInventory);
            products.MapGet("/", ListAsync);
            products.MapGet("/{id:guid}", GetAsync).WithName(GetProductRoute);
            products.MapGet("/{id:guid}/movements", ListStockMovementsAsync);
            products.MapPost("/{id:guid}/receive", ReceiveStockAsync).RequireAuthorization(Policies.ManageInventory);
            products.MapPost("/{id:guid}/ship", ShipStockAsync).RequireAuthorization(Policies.ManageInventory);

            return app;
        }
    }

    private static async Task<CreatedAtRoute<ProductResponse>> CreateAsync(
        CreateProductRequest request,
        CreateProductHandler handler,
        CancellationToken cancellationToken)
    {
        var product = await handler.HandleAsync(new CreateProductCommand(request.Sku, request.Name), cancellationToken);
        return TypedResults.CreatedAtRoute(product, GetProductRoute, new { id = product.Id });
    }

    private static async Task<Ok<PagedResult<ProductResponse>>> ListAsync(
        ListProductsHandler handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize) =>
        TypedResults.Ok(await handler.HandleAsync(
            new ListProductsQuery(new PageRequest(page, pageSize)), cancellationToken));

    private static async Task<Ok<ProductResponse>> GetAsync(
        Guid id,
        GetProductHandler handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(new GetProductQuery(id), cancellationToken));

    private static async Task<Ok<PagedResult<StockMovementResponse>>> ListStockMovementsAsync(
        Guid id,
        ListStockMovementsHandler handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize) =>
        TypedResults.Ok(await handler.HandleAsync(
            new ListStockMovementsQuery(id, new PageRequest(page, pageSize)), cancellationToken));

    private static async Task<Ok<ProductResponse>> ReceiveStockAsync(
        Guid id,
        StockQuantityRequest request,
        ReceiveStockHandler handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(new ReceiveStockCommand(id, request.Quantity), cancellationToken));

    private static async Task<Ok<ProductResponse>> ShipStockAsync(
        Guid id,
        StockQuantityRequest request,
        ShipStockHandler handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(new ShipStockCommand(id, request.Quantity), cancellationToken));
}
