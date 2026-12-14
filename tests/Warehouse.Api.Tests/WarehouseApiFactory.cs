using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Warehouse.Domain.Tenants;
using Warehouse.Infrastructure.Persistence;
using Warehouse.Infrastructure.Tests.Support;

namespace Warehouse.Api.Tests;

/// <summary>
/// Hosts the real API in memory. Only two things are swapped: the database (SQLite in memory)
/// and the token signing key, so tests can mint tokens the way an identity provider would.
/// </summary>
public sealed class WarehouseApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string Issuer = "https://identity.test";
    private const string Audience = "warehouse-api";

    private readonly SymmetricSecurityKey _signingKey = new(RandomNumberGenerator.GetBytes(32));
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public async ValueTask InitializeAsync()
    {
        await _connection.OpenAsync();

        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WarehouseDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
        dbContext.Tenants.AddRange(Tenant.Create("contoso", "Contoso Ltd."), Tenant.Create("fabrikam", "Fabrikam Inc."));
        await dbContext.SaveChangesAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _connection.DisposeAsync();
    }

    /// <summary>Creates a client that sends a signed access token with the given tenant and roles.</summary>
    public HttpClient CreateClientFor(string? tenant, params string[] roles)
    {
        var claims = new Dictionary<string, object> { ["sub"] = Guid.NewGuid().ToString() };
        if (tenant is not null)
        {
            claims["tenant"] = tenant;
        }

        if (roles.Length > 0)
        {
            claims["role"] = roles;
        }

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Claims = claims,
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256),
        });

        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Warehouse", "replaced-in-tests");
        builder.UseSetting("BackgroundJobs:LowStockMonitor:Enabled", "false");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<WarehouseDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<WarehouseDbContext>>();
            services.AddDbContext<WarehouseDbContext>(options => options
                .UseSqlite(_connection)
                .ReplaceService<IModelCustomizer, SqliteModelCustomizer>());

            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.TokenValidationParameters.ValidIssuer = Issuer;
                options.TokenValidationParameters.ValidAudience = Audience;
                options.TokenValidationParameters.IssuerSigningKey = _signingKey;
            });
        });
    }
}
