using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Warehouse.Infrastructure.Tests.Support;

/// <summary>
/// SQLite cannot compare or ORDER BY <see cref="DateTimeOffset"/> values, which PostgreSQL does natively.
/// In tests only, they are stored as a sortable number so ledger queries run unchanged.
/// Plug in with <c>ReplaceService&lt;IModelCustomizer, SqliteModelCustomizer&gt;()</c>.
/// </summary>
internal sealed class SqliteModelCustomizer(ModelCustomizerDependencies dependencies)
    : RelationalModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);

        var properties = modelBuilder.Model.GetEntityTypes()
            .SelectMany(entityType => entityType.GetProperties())
            .Where(property => property.ClrType == typeof(DateTimeOffset));

        foreach (var property in properties)
        {
            property.SetValueConverter(new DateTimeOffsetToBinaryConverter());
        }
    }
}
