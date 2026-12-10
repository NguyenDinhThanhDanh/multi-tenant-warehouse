using Warehouse.Domain.Common;
using Warehouse.Domain.Tenants;

namespace Warehouse.Domain.Tests.Tenants;

public sealed class TenantTests
{
    [Fact]
    public void Create_lowercases_the_identifier_and_activates_the_tenant()
    {
        var tenant = Tenant.Create("Contoso-EU", "Contoso Europe");

        Assert.Equal("contoso-eu", tenant.Identifier);
        Assert.True(tenant.IsActive);
    }

    [Theory]
    [InlineData("-contoso")]
    [InlineData("contoso-")]
    [InlineData("con toso")]
    [InlineData("contoso_eu")]
    public void Create_rejects_identifiers_that_are_not_url_safe(string identifier) =>
        Assert.Throws<DomainException>(() => Tenant.Create(identifier, "Contoso"));
}
