namespace Warehouse.Domain.Common;

/// <summary>
/// Base type for entities: objects defined by their identity rather than their attributes.
/// </summary>
public abstract class Entity<TId>
    where TId : struct
{
    public TId Id { get; protected init; }
}
