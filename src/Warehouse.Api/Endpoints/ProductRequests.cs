namespace Warehouse.Api.Endpoints;

public sealed record CreateProductRequest(string Sku, string Name);

public sealed record StockQuantityRequest(int Quantity);
