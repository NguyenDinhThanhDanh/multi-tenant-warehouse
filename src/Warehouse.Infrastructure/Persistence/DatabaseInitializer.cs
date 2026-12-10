using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Warehouse.Domain.Tenants;

namespace Warehouse.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    extension(IServiceProvider services)
    {
        /// <summary>
        /// Applies pending migrations and adds two demo tenants to an empty database.
        /// Meant for local development; production should run migrations as a deployment step.
        /// </summary>
        public async Task InitializeDatabaseAsync(CancellationToken cancellationToken = default)
        {
            await using var scope = services.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<WarehouseDbContext>();

            await dbContext.Database.MigrateAsync(cancellationToken);

            if (await dbContext.Tenants.AnyAsync(cancellationToken))
            {
                return;
            }

            dbContext.Tenants.AddRange(
                Tenant.Create("contoso", "Contoso Ltd."),
                Tenant.Create("fabrikam", "Fabrikam Inc."));

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
