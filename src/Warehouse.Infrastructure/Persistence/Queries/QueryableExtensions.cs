using Microsoft.EntityFrameworkCore;
using Warehouse.Application.Common;

namespace Warehouse.Infrastructure.Persistence.Queries;

internal static class QueryableExtensions
{
    extension<T>(IQueryable<T> query)
    {
        /// <summary>
        /// Runs exactly two SQL queries: a COUNT and one page of rows.
        /// The query must be ordered by a unique key (or end with one), otherwise rows can repeat or vanish between pages.
        /// </summary>
        public async Task<PagedResult<T>> ToPagedResultAsync(PageRequest page, CancellationToken cancellationToken)
        {
            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .Skip(page.Skip)
                .Take(page.PageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<T>(items, page.Page, page.PageSize, totalCount);
        }
    }
}
