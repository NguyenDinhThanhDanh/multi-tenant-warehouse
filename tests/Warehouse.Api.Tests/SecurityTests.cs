using System.Net;
using System.Net.Http.Json;
using Warehouse.Api.Endpoints;
using Warehouse.Api.Security;
using Warehouse.Application.Common;
using Warehouse.Application.Products;

namespace Warehouse.Api.Tests;

/// <summary>
/// End-to-end checks of the security chain: authentication → authorization → tenant resolution → data isolation.
/// </summary>
public sealed class SecurityTests(WarehouseApiFactory api) : IClassFixture<WarehouseApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Health_check_is_public()
    {
        var response = await api.CreateClient().GetAsync("/health", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Products_require_a_signed_in_user()
    {
        var response = await api.CreateClient().GetAsync("/api/products", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unknown-company")]
    public async Task Users_without_a_valid_tenant_are_forbidden(string? tenant)
    {
        var response = await api.CreateClientFor(tenant).GetAsync("/api/products", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Users_without_the_manager_role_can_read_but_not_change_inventory()
    {
        var client = api.CreateClientFor("contoso");

        var list = await client.GetAsync("/api/products", Ct);
        var create = await client.PostAsJsonAsync("/api/products", NewProduct(), Ct);

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task Products_are_only_visible_within_the_tenant_from_the_token()
    {
        var contoso = api.CreateClientFor("contoso", Roles.InventoryManager);
        var fabrikam = api.CreateClientFor("fabrikam", Roles.InventoryManager);

        var created = await contoso.PostAsJsonAsync("/api/products", NewProduct(), Ct);
        var product = await created.Content.ReadFromJsonAsync<ProductResponse>(Ct);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await contoso.GetAsync($"/api/products/{product!.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await fabrikam.GetAsync($"/api/products/{product.Id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Stock_changes_appear_in_the_tenants_ledger_only()
    {
        var contoso = api.CreateClientFor("contoso", Roles.InventoryManager);
        var fabrikam = api.CreateClientFor("fabrikam", Roles.InventoryManager);
        var created = await contoso.PostAsJsonAsync("/api/products", NewProduct(), Ct);
        var product = await created.Content.ReadFromJsonAsync<ProductResponse>(Ct);

        await contoso.PostAsJsonAsync($"/api/products/{product!.Id}/receive", new StockQuantityRequest(8), Ct);
        await contoso.PostAsJsonAsync($"/api/products/{product.Id}/ship", new StockQuantityRequest(3), Ct);

        var contosoLedger = await contoso.GetStringAsync($"/api/products/{product.Id}/movements", Ct);
        var contosoWholeLedger = await contoso.GetStringAsync("/api/stock-movements", Ct);
        var fabrikamProductLedger = await fabrikam.GetAsync($"/api/products/{product.Id}/movements", Ct);
        var fabrikamWholeLedger = await fabrikam.GetFromJsonAsync<PagedResult<StockMovementResponse>>(
            "/api/stock-movements", Ct);

        // Newest first, enum as text, product details included.
        Assert.Matches("\"type\":\"Shipment\".*\"quantityAfter\":5.*\"type\":\"Receipt\".*\"quantityAfter\":8", contosoLedger);
        Assert.Contains(product.Sku, contosoLedger, StringComparison.Ordinal);
        Assert.Contains(product.Id.ToString(), contosoWholeLedger, StringComparison.Ordinal);

        // For another tenant the product does not exist, and its movements never show up in their ledger.
        Assert.Equal(HttpStatusCode.NotFound, fabrikamProductLedger.StatusCode);
        Assert.DoesNotContain(fabrikamWholeLedger!.Items, movement => movement.ProductId == product.Id);
    }

    private static CreateProductRequest NewProduct() => new($"SKU-{Guid.NewGuid():N}"[..20], "Test product");
}
