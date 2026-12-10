namespace Warehouse.Application.Common;

/// <summary>
/// Commits every change made during a use case in a single transaction.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
