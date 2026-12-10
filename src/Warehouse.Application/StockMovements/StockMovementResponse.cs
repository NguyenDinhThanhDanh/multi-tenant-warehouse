using Warehouse.Domain.Products;

namespace Warehouse.Application.StockMovements;

/// <summary>A ledger line, including the product's SKU and name so clients need no extra calls.</summary>
public sealed record StockMovementResponse(
    Guid Id,
    Guid ProductId,
    string Sku,
    string ProductName,
    StockMovementType Type,
    int Quantity,
    int QuantityAfter,
    DateTime OccurredAtUtc);
