using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Warehouse.Domain.Tenants;

namespace Warehouse.Infrastructure.Persistence.Converters;

internal sealed class TenantIdConverter()
    : ValueConverter<TenantId, Guid>(id => id.Value, value => new TenantId(value));
