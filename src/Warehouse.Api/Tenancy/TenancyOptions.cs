namespace Warehouse.Api.Tenancy;

public sealed class TenancyOptions
{
    public const string SectionName = "Tenancy";

    /// <summary>
    /// Access-token claim that holds the user's tenant identifier, for example <c>"tenant": "contoso"</c>.
    /// In Keycloak, emit it with a user-attribute or group protocol mapper.
    /// </summary>
    public string ClaimType { get; set; } = "tenant";
}
