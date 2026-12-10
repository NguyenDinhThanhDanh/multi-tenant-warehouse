namespace Warehouse.Api.Tenancy;

internal static class TenancyExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddTenancy(IConfiguration configuration)
        {
            services.Configure<TenancyOptions>(configuration.GetSection(TenancyOptions.SectionName));
            services.AddSingleton<ITenantResolver, ClaimTenantResolver>();

            return services;
        }
    }

    extension(RouteGroupBuilder group)
    {
        /// <summary>
        /// Makes every endpoint in the group tenant-scoped. Endpoints outside such a group
        /// (health checks, OpenAPI, future tenant administration) stay tenant-agnostic.
        /// </summary>
        public RouteGroupBuilder RequireTenant() =>
            group.AddEndpointFilter<RouteGroupBuilder, TenantResolutionFilter>();
    }
}
