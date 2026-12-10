# Multi-tenant Warehouse

A minimal base for a warehouse that stores goods for several companies (**tenants**).
Built with .NET 10 (LTS), C# 14, ASP.NET Core minimal APIs, EF Core 10 and PostgreSQL.

## Architecture

Clean architecture: dependencies only point inwards.

```
Api ──► Infrastructure ──► Application ──► Domain
 └───────────────────────────►┘
```

| Project | Responsibility | Depends on |
|---|---|---|
| `Warehouse.Domain` | Entities and business rules (`Tenant`, `Product`). No framework code. | nothing |
| `Warehouse.Application` | Use cases (one handler per use case) and the abstractions they need (`IProductRepository`, `ITenantContext`, `IUnitOfWork`). | Domain |
| `Warehouse.Infrastructure` | EF Core + PostgreSQL, repositories, tenant storage, **tenant isolation**. | Application |
| `Warehouse.Api` | HTTP: endpoints, tenant resolution, error handling. The composition root. | Application, Infrastructure |

## Multi-tenancy

**Strategy: one shared database, with a `TenantId` column on every tenant-owned table.**
It is the simplest model to run and keeps all scaling options open.

How a request flows:

1. `HeaderTenantResolver` reads the tenant identifier from the `X-Tenant` header (for example `contoso`).
2. `TenantResolutionFilter` looks it up through `ITenantStore` (cached), and returns 400/404 if the tenant is missing, unknown or inactive.
3. The tenant is stored in the scoped `TenantContext`.
4. `WarehouseDbContext` enforces isolation for every entity that implements `ITenantOwned`:
   - **reads**: a named global query filter (`TenantFilter`) adds `WHERE "TenantId" = @currentTenant` to every query;
   - **writes**: `SaveChanges` refuses to insert, update or delete a row that belongs to another tenant;
   - **fail closed**: if no tenant was resolved, the query throws instead of returning every tenant's data.

As a result, application code and repositories **never pass a tenant id around**. A new tenant-owned
entity only has to implement `ITenantOwned`. `TenantIsolationTests` prove these guarantees.

Endpoints opt in with `.RequireTenant()` on their route group. Health checks and OpenAPI stay tenant-agnostic.

## Getting started

Requirements: .NET 10 SDK, and Docker or Podman.

```bash
docker compose up -d                        # PostgreSQL on localhost:5432
dotnet tool restore                         # dotnet-ef
dotnet run --project src/Warehouse.Api      # http://localhost:5080
```

In Development the API applies migrations and seeds two tenants on startup: `contoso` and `fabrikam`.
Try it with `src/Warehouse.Api/Warehouse.Api.http`, or open the OpenAPI document at `/openapi/v1.json`.

```bash
curl -X POST localhost:5080/api/products -H "X-Tenant: contoso" \
     -H "Content-Type: application/json" -d '{"sku":"box-small","name":"Small box"}'
```

### Endpoints

| Method | Route | |
|---|---|---|
| `POST` | `/api/products` | Create a product (SKU unique per tenant) |
| `GET` | `/api/products?page=&pageSize=` | List products |
| `GET` | `/api/products/{id}` | Get a product |
| `POST` | `/api/products/{id}/receive` | Receive stock `{ "quantity": n }` |
| `POST` | `/api/products/{id}/ship` | Ship stock `{ "quantity": n }` |
| `GET` | `/health` | Health check (no tenant needed) |

Errors are returned as RFC 9457 problem details: 404 not found, 409 conflict, 422 business-rule violation.

### Tests and migrations

```bash
dotnet test
dotnet ef migrations add <Name> --project src/Warehouse.Infrastructure \
  --startup-project src/Warehouse.Api --output-dir Persistence/Migrations -- --environment Development
```

## Adding a feature

1. **Domain**: add the entity and its rules. Implement `ITenantOwned` if it belongs to a tenant.
2. **Application**: add a `record` for the input and a `…Handler` class per use case, plus a repository interface. Register the handlers in `DependencyInjection.cs`.
3. **Infrastructure**: add an `IEntityTypeConfiguration`, the repository, and a migration.
4. **Api**: map the endpoints in a route group with `.RequireTenant()`.

## Conventions

- Central package versions in `Directory.Packages.props`. Shared build settings in `Directory.Build.props`.
- Nullable reference types are on, and warnings are errors. Code style is enforced on build (`.editorconfig`).
- Entities protect their own invariants: private setters, factory methods, `DomainException` on invalid input.
- Ids are `Guid.CreateVersion7()` (time-ordered, index-friendly). `TenantId` is strongly typed.

## Natural next steps

- **Authentication**: resolve the tenant from a token claim instead of a header, so callers cannot choose any tenant.
- **Optimistic concurrency** on stock changes (for example PostgreSQL `xmin`), so parallel shipments cannot oversell.
- **Tenant administration** endpoints (onboarding, deactivation), outside the tenant-scoped group.
- **Integration tests** through `WebApplicationFactory` with Testcontainers.
- **Database per tenant** for large customers: implement a connection string lookup per tenant. The `ITenantContext` seam stays the same.
