namespace Warehouse.Domain.Common;

/// <summary>
/// Small input checks shared by entities. Each one returns the accepted value so it can be used inline.
/// </summary>
internal static class Guard
{
    public static string NotEmpty(string? value, int maxLength, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{field} is required.");
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength
            ? trimmed
            : throw new DomainException($"{field} must be at most {maxLength} characters.");
    }

    public static int Positive(int value, string field) =>
        value > 0 ? value : throw new DomainException($"{field} must be greater than zero.");
}
