using Warehouse.Application.Common;

namespace Warehouse.Application.Tests.Support;

/// <summary>A unit of work that loses the race a set number of times, then saves.</summary>
internal sealed class FakeUnitOfWork(int conflictsBeforeSuccess = 0) : IUnitOfWork
{
    private int _conflictsLeft = conflictsBeforeSuccess;

    public int SaveCalls { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCalls++;

        if (_conflictsLeft > 0)
        {
            _conflictsLeft--;
            throw new ConcurrencyConflictException("Another request saved first.");
        }

        return Task.FromResult(1);
    }
}
