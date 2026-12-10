using Warehouse.Application.Tenancy;
using Warehouse.Infrastructure.Tenancy;

namespace Warehouse.Api.Tenancy;

/// <summary>
/// Resolves the tenant of the signed-in user before a tenant-scoped endpoint runs.
/// Runs after authentication, so the user is known; a user without a valid tenant is forbidden.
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
            return Forbidden("Your account is not assigned to a tenant.");
        }

        var tenant = await services.GetRequiredService<ITenantStore>()
            .FindActiveAsync(identifier, httpContext.RequestAborted);

        if (tenant is null)
        {
            return Forbidden("Your tenant does not exist or is not active.");
        }

        services.GetRequiredService<TenantContext>().SetTenant(tenant.Id);

        return await next(context);
    }

    private static IResult Forbidden(string detail) =>
        TypedResults.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden", detail: detail);
}
