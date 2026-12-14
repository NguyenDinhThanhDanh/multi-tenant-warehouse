namespace Warehouse.Application.Common;

/// <summary>Thrown when a requested resource does not exist for the current tenant.</summary>
public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} '{key}' was not found.");

/// <summary>Thrown when a request conflicts with the current state, such as a duplicate key.</summary>
public sealed class ConflictException(string message) : Exception(message);

/// <summary>
/// Thrown when another request saved the same data first, so this change was based on a stale read.
/// Nothing was saved; the operation can be retried on fresh data.
/// </summary>
public sealed class ConcurrencyConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);
