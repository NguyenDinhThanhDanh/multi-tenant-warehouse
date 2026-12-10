using Warehouse.Application.Tenancy;
using Warehouse.Infrastructure.Tenancy;

namespace Warehouse.Api.Tenancy;

/// <summary>
/// Resolves the tenant before a tenant-scoped endpoint runs, and rejects the request when there is none.
/// </summary>
internal sealed class TenantResolutionFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var services = httpContext.RequestServices;

        var identifier = services.GetRequiredService<ITenantResolver>().ResolveIdentifier(httpContext);
        if (identifier is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Tenant is required",
                detail: "The request does not identify a tenant.");
        }

        var tenant = await services.GetRequiredService<ITenantStore>()
            .FindActiveAsync(identifier, httpContext.RequestAborted);

        if (tenant is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Tenant not found",
                detail: $"There is no active tenant '{identifier}'.");
        }

        services.GetRequiredService<TenantContext>().SetTenant(tenant.Id);

        return await next(context);
    }
}
