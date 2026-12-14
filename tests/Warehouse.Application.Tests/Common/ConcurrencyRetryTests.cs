using Warehouse.Application.Common;
using Warehouse.Application.Tests.Support;

namespace Warehouse.Application.Tests.Common;

public sealed class ConcurrencyRetryTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Saves_once_when_there_is_no_conflict()
    {
        var unitOfWork = new FakeUnitOfWork();
        var attempts = 0;

        var result = await ConcurrencyRetry.ExecuteAsync(unitOfWork, _ => Task.FromResult(++attempts), Ct);

        Assert.Equal(1, result);
        Assert.Equal(1, unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Runs_the_whole_attempt_again_and_succeeds_after_a_conflict()
    {
        var unitOfWork = new FakeUnitOfWork(conflictsBeforeSuccess: 2);
        var attempts = 0;

        var result = await ConcurrencyRetry.ExecuteAsync(unitOfWork, _ => Task.FromResult(++attempts), Ct);

        Assert.Equal(3, result); // The value of the attempt that was saved.
        Assert.Equal(3, unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Gives_up_after_three_attempts_and_lets_the_conflict_through()
    {
        var unitOfWork = new FakeUnitOfWork(conflictsBeforeSuccess: int.MaxValue);
        var attempts = 0;

        await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => ConcurrencyRetry.ExecuteAsync(unitOfWork, _ => Task.FromResult(++attempts), Ct));

        Assert.Equal(ConcurrencyRetry.MaxAttempts, attempts);
        Assert.Equal(ConcurrencyRetry.MaxAttempts, unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Does_not_retry_other_errors()
    {
        var unitOfWork = new FakeUnitOfWork();
        var attempts = 0;

        await Assert.ThrowsAsync<NotFoundException>(() => ConcurrencyRetry.ExecuteAsync<int>(
            unitOfWork,
            _ =>
            {
                attempts++;
                throw new NotFoundException("Product", Guid.Empty);
            },
            Ct));

        Assert.Equal(1, attempts);
        Assert.Equal(0, unitOfWork.SaveCalls);
    }
}
