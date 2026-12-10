namespace Warehouse.Api.Tenancy;

internal static class TenantEndpointExtensions
{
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
