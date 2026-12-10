namespace Warehouse.Domain.Tenants;

/// <summary>
/// Strongly typed tenant identifier, so a tenant id can never be mixed up with another <see cref="Guid"/>.
/// </summary>
public readonly record struct TenantId(Guid Value)
{
    public static TenantId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
