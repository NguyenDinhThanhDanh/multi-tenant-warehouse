namespace Warehouse.Application.Common;

/// <summary>
/// A page of a list. Out-of-range input is corrected rather than rejected,
/// and the page size is capped so a client can never load a whole table at once.
/// </summary>
public sealed record PageRequest
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    private const int MaxPage = int.MaxValue / MaxPageSize; // Keeps Skip from overflowing.

    public PageRequest(int page = 1, int pageSize = DefaultPageSize)
    {
        Page = Math.Clamp(page, 1, MaxPage);
        PageSize = Math.Clamp(pageSize, 1, MaxPageSize);
    }

    public int Page { get; }

    public int PageSize { get; }

    public int Skip => (Page - 1) * PageSize;
}
