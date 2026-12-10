namespace Warehouse.Domain.Common;

/// <summary>
/// Thrown when an operation would break a business rule or create an invalid entity.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
