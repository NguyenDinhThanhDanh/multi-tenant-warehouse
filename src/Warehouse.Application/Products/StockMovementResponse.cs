using Warehouse.Domain.Products;

namespace Warehouse.Application.Products;

public sealed record StockMovementResponse(
    Guid Id,
    Guid ProductId,
    string Sku,
    string Name,
    MovementType Type,
    int Quantity,
    int QuantityAfter,
    DateTimeOffset OccurredAt);
