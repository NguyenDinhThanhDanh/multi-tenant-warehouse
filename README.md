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
| `Warehouse.Domain` | Entities and business rules (`Tenant`, `Product`, `StockMovement`). No framework code. | nothing |
| `Warehouse.Application` | Use cases (one handler per use case) and the abstractions they need (`IProductRepository`, `ITenantContext`, `IUnitOfWork`). | Domain |
| `Warehouse.Infrastructure` | EF Core + PostgreSQL, repositories, tenant storage, **tenant isolation**, background jobs. | Application |
| `Warehouse.Api` | HTTP: endpoints, authentication, tenant resolution, error handling. The composition root. | Application, Infrastructure |

## Multi-tenancy

**Strategy: one shared database, with a `TenantId` column on every tenant-owned table.**
It is the simplest model to run and keeps all scaling options open.

How a request flows:

1. The user is authenticated from the bearer token (see [Authentication](#authentication-and-authorization)).
2. `ClaimTenantResolver` reads the tenant identifier from the token's `tenant` claim (for example `contoso`).
   The identity provider signs the token, so a caller cannot switch to another company.
3. `TenantResolutionFilter` looks it up through `ITenantStore` (cached), and returns 403 if the claim is missing or the tenant is unknown or inactive.
4. The tenant is stored in the scoped `TenantContext`.
5. `WarehouseDbContext` enforces isolation for every entity that implements `ITenantOwned`:
   - **reads**: a named global query filter (`TenantFilter`) adds `WHERE "TenantId" = @currentTenant` to every query;
   - **writes**: `SaveChanges` refuses to insert, update or delete a row that belongs to another tenant;
   - **fail closed**: if no tenant was resolved, the query throws instead of returning every tenant's data.

As a result, application code and repositories **never pass a tenant id around**. A new tenant-owned
entity only has to implement `ITenantOwned`. `TenantIsolationTests` prove these guarantees.

Endpoints opt in with `.RequireTenant()` on their route group. Health checks and OpenAPI stay tenant-agnostic.

## Data access

**Writes go through entities; reads project straight to DTOs.**

- **Commands** load the entity, call its methods (which enforce the rules), and save once. Receiving or shipping stock
  also adds a `StockMovement` to `Product.Movements`; EF Core saves it in the same transaction as the stock change,
  so stock and ledger can't disagree. `Movements` only holds what was added since the product was loaded, never the
  whole history: the ledger is read through its own queries.
- **Queries** use `Select(...)` into response records: the database returns only the needed columns, and nothing is tracked.

**No N+1.** The ledger shows each movement with its product's SKU and name. Reading `movement.Product.Sku` inside the
projection makes EF Core emit one SQL `JOIN`, so a page costs one query instead of 1 + N.
`StockLedgerQueryTests` counts the SQL commands to prove it: always 2 (count + page), whether there are 3 or 30 products.

**Pagination.** Every list takes a `PageRequest` (page from 1, size capped at 100) and returns `PagedResult<T>`
(`items`, `page`, `pageSize`, `totalCount`, `totalPages`). One helper, `ToPagedResultAsync`, runs it everywhere.
Lists are always ordered by a unique key (`Sku`, or `OccurredAt` then `Id`), so rows never repeat or vanish between pages.

**Concurrency.** Two shipments of 4 on a stock of 5 must not both succeed. `Product.Version` goes up on every stock
change and is an EF Core concurrency token, so an `UPDATE` only applies if the row still has the version it was read
with. The second writer gets a `ConcurrencyConflictException`; nothing of its change is saved, and the context forgets
its stale entities. `ConcurrencyRetry` then runs the receive or ship use case again on fresh data, up to 3 attempts:
the retried shipment re-checks the stock and fails with a 422 if it no longer fits. A conflict that survives all
attempts returns 409. `ConcurrencyTests` reproduces the race with two contexts.

## Background jobs

`LowStockMonitor` (a `BackgroundService`) runs on a `PeriodicTimer` and reports products at or below a threshold, for every active tenant.

The key detail is **scopes**. A hosted service is a singleton that lives as long as the app, while `WarehouseDbContext` is
scoped (short-lived, not thread-safe, bound to one tenant). So the job never injects the `DbContext`. It uses
`IServiceScopeFactory` to open **one scope per tenant**, sets that scope's `TenantContext` itself (there is no HTTP
request), and calls the same use case an endpoint would. The query filters then isolate tenants as usual.

It also handles failures: one failing tenant doesn't stop the others, and a failed run is logged instead of crashing the
app (an unhandled exception in a `BackgroundService` stops the host).

```json
"BackgroundJobs": { "LowStockMonitor": { "Enabled": true, "Interval": "01:00:00", "Threshold": 10 } }
```

Development runs it every 30 seconds. `LowStockMonitorTests` runs it with the real service registrations against two tenants.

## Authentication and authorization

The API is an **OAuth 2.0 resource server**: it validates JWT bearer tokens, but never issues them or stores users.
That is exactly its role behind Keycloak, so today's setup carries over unchanged.

- **Authentication**: `AddJwtBearer()` reads its settings from `Authentication:Schemes:Bearer` in configuration.
- **Secure by default**: a fallback policy requires a signed-in user on every endpoint. `/health` and `/openapi` opt out with `AllowAnonymous()`.
- **Authorization**: endpoints depend on **policies**, never on roles directly (`Security/Roles.cs`):

  | Policy | Rule | Used by |
  |---|---|---|
  | (fallback) | signed-in user | reading products |
  | `ManageInventory` | role `inventory-manager` | create product, receive and ship stock |

- **Tenant**: comes from the claim named in `Tenancy:ClaimType` (default `tenant`).

Responses: 401 when the token is missing or invalid, 403 when the user lacks the role or has no valid tenant.

### Local development tokens

Development uses `dotnet user-jwts`, which ships with the SDK. It signs tokens with a key kept in your user secrets
and already matches `appsettings.Development.json`:

```bash
# Manager at Contoso
dotnet user-jwts create --project src/Warehouse.Api --name alice --claim tenant=contoso --role inventory-manager --output token
# Read-only user at Contoso
dotnet user-jwts create --project src/Warehouse.Api --name bob --claim tenant=contoso --output token
```

Send the token as `Authorization: Bearer <token>`.

### Switching to Keycloak

1. In Keycloak, create a realm (for example `warehouse`) and a client for the API.
   Add protocol mappers so the access token contains:
   - an audience for the API;
   - the user's tenant, as a `tenant` claim (for example from a user attribute or group);
   - the user's roles (realm or client roles, such as `inventory-manager`).
2. Replace the Bearer settings for that environment:

   ```json
   "Authentication": {
     "Schemes": {
       "Bearer": {
         "Authority": "https://keycloak.example.com/realms/warehouse",
         "ValidAudiences": [ "warehouse-api" ]
       }
     }
   }
   ```

   Issuer and signing keys are then discovered from the realm's OpenID Connect metadata.
3. Keycloak puts roles in a nested `realm_access.roles` claim by default. Either add a mapper that emits a flat `role`
   claim, or add an `IClaimsTransformation` that copies those roles into role claims. No endpoint or policy changes.

## Getting started

Requirements: .NET 10 SDK, and Docker or Podman.

```bash
docker compose up -d                        # PostgreSQL on localhost:5432
dotnet tool restore                         # dotnet-ef
dotnet run --project src/Warehouse.Api      # http://localhost:5080
```

In Development the API applies migrations and seeds two tenants on startup: `contoso` and `fabrikam`.
Create a [development token](#local-development-tokens), then try the API with `src/Warehouse.Api/Warehouse.Api.http`.
The OpenAPI document is at `/openapi/v1.json`.

```bash
TOKEN=$(dotnet user-jwts create --project src/Warehouse.Api --claim tenant=contoso --role inventory-manager --output token)
curl -X POST localhost:5080/api/products -H "Authorization: Bearer $TOKEN" \
     -H "Content-Type: application/json" -d '{"sku":"box-small","name":"Small box"}'
```

### Endpoints

| Method | Route | |
|---|---|---|
| `POST` | `/api/products` | Create a product (SKU unique per tenant). Needs `ManageInventory` |
| `GET` | `/api/products?page=&pageSize=` | List products, by SKU |
| `GET` | `/api/products/{id}` | Get a product |
| `POST` | `/api/products/{id}/receive` | Receive stock `{ "quantity": n }`. Needs `ManageInventory` |
| `POST` | `/api/products/{id}/ship` | Ship stock `{ "quantity": n }`. Needs `ManageInventory` |
| `GET` | `/api/products/{id}/movements?page=&pageSize=` | One product's ledger, newest first (404 if the product doesn't exist) |
| `GET` | `/api/stock-movements?page=&pageSize=` | The tenant's whole ledger, newest first, with product SKU and name |
| `GET` | `/health` | Health check (anonymous) |

Errors are returned as RFC 9457 problem details: 404 not found, 409 conflict (duplicate SKU, or a concurrent change
that kept winning), 422 business-rule violation.

### Tests and migrations

- `Warehouse.Domain.Tests`: business rules.
- `Warehouse.Application.Tests`: use-case logic with fakes, such as retrying after a concurrency conflict.
- `Warehouse.Infrastructure.Tests`: tenant isolation, the no-N+1 guarantee, paging, and the background job (SQLite in memory).
  SQLite can't sort `DateTimeOffset`, so the tests store it as a number (`SqliteModelCustomizer`); PostgreSQL needs nothing.
- `Warehouse.Api.Tests`: the full HTTP pipeline (token → policy → tenant → data) through `WebApplicationFactory`, with tokens signed by a test key.

```bash
dotnet test
dotnet ef migrations add <Name> --project src/Warehouse.Infrastructure \
  --startup-project src/Warehouse.Api --output-dir Persistence/Migrations -- --environment Development
```

## Adding a feature

1. **Domain**: add the entity and its rules. Implement `ITenantOwned` if it belongs to a tenant.
2. **Application**: add a `record` for the input and a `…Handler` class per use case, plus a repository interface. Register the handlers in `DependencyInjection.cs`. List queries take a `PageRequest`.
3. **Infrastructure**: add an `IEntityTypeConfiguration`, the repository (reads: ordered `Select` + `ToPagedResultAsync`), and a migration.
4. **Api**: map the endpoints in a route group with `.RequireTenant()`. Add `.RequireAuthorization(<policy>)` to endpoints that change data.

## Conventions

- Central package versions in `Directory.Packages.props`. Shared build settings in `Directory.Build.props`.
- Nullable reference types are on, and warnings are errors. Code style is enforced on build (`.editorconfig`).
- Entities protect their own invariants: private setters, factory methods, `DomainException` on invalid input.
- Ids are `Guid.CreateVersion7()` (time-ordered, index-friendly). `TenantId` is strongly typed.
- Time comes from `TimeProvider` (injected), never `DateTime.Now`, so it can be faked in tests. Times are
  `DateTimeOffset`, normalized to UTC before they are stored.
- Enums are stored and returned as text (`"Receipt"`), not numbers.

## Natural next steps

- **Tenant administration** endpoints (onboarding, deactivation), outside the tenant-scoped group.
- **Current user** (`ICurrentUser` in Application) once a use case needs it, for example for audit fields.
- **Warehouse staff across tenants**: an operator role that may act for several tenants, if the business needs it.
- **Integration tests against PostgreSQL** with Testcontainers.
- **Database per tenant** for large customers: implement a connection string lookup per tenant. The `ITenantContext` seam stays the same.
