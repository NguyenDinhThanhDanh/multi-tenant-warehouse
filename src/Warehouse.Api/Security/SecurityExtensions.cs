using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace Warehouse.Api.Security;

internal static class SecurityExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// The API is an OAuth 2.0 resource server: it validates bearer tokens but never issues them.
        /// Token validation is configured in <c>Authentication:Schemes:Bearer</c> (Authority, ValidAudiences, …),
        /// so moving from development tokens to Keycloak is a configuration change.
        /// </summary>
        public IServiceCollection AddSecurity()
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

            services.AddAuthorizationBuilder()
                // Secure by default: every endpoint needs a signed-in user unless it opts out with AllowAnonymous.
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
                .AddPolicy(Policies.ManageInventory, policy => policy.RequireRole(Roles.InventoryManager));

            return services;
        }
    }
}
