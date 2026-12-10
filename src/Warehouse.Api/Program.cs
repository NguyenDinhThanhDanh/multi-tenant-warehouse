using System.Text.Json.Serialization;
using Warehouse.Api.Endpoints;
using Warehouse.Api.ErrorHandling;
using Warehouse.Api.Security;
using Warehouse.Api.Tenancy;
using Warehouse.Application;
using Warehouse.Infrastructure;
using Warehouse.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddSecurity()
    .AddTenancy(builder.Configuration);

// Enums travel as readable strings ("Receipt"), not numbers.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    await app.Services.InitializeDatabaseAsync();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapProductEndpoints();
app.MapStockMovementEndpoints();

await app.RunAsync();
