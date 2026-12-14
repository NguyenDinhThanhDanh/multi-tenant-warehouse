namespace Warehouse.Application.Common;

/// <summary>
/// Runs a "load, change, save" use case again when another request saved the same data first.
/// Each attempt must load its data itself: after a conflict the unit of work has forgotten the stale entities,
/// so the next attempt reads the latest values and re-checks the business rules against them.
/// </summary>
public static class ConcurrencyRetry
{
    /// <summary>Total attempts, the first one included. After the last, the conflict reaches the caller (409).</summary>
    public const int MaxAttempts = 3;

    public static async Task<TResult> ExecuteAsync<TResult>(
        IUnitOfWork unitOfWork,
        Func<CancellationToken, Task<TResult>> attempt,
        CancellationToken cancellationToken = default)
    {
        for (var attemptNumber = 1; ; attemptNumber++)
        {
            var result = await attempt(cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return result;
            }
            catch (ConcurrencyConflictException) when (attemptNumber < MaxAttempts)
            {
                // Someone else won this round. Go again on fresh data.
            }
        }
    }
}
