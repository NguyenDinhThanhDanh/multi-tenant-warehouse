namespace Warehouse.Api.Security;

/// <summary>
/// Role names exactly as the identity provider puts them in the access token.
/// </summary>
public static class Roles
{
    /// <summary>May create products and move stock in and out.</summary>
    public const string InventoryManager = "inventory-manager";
}

/// <summary>
/// Authorization policies. Endpoints depend on policies, never on roles directly,
/// so the rules behind a policy can change in one place.
/// </summary>
public static class Policies
{
    public const string ManageInventory = nameof(ManageInventory);
}
