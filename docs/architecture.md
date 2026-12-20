# Architecture Overview — Timelimit (Document Retrieval RAG System)

## Technology Stack
- **Backend:** .NET 10 ASP.NET Core Web API
- **Frontend:** Angular 21 (standalone components, signals-ready, SCSS/CSS)
- **Database:** MS SQL Server 2022 / LocalDB (`MSSQLLocalDB`)
- **Authentication:** OpenIddict (OAuth 2.0 / OIDC) + ASP.NET Core Identity
- **ORM:** Entity Framework Core 10 (`Microsoft.EntityFrameworkCore.SqlServer`)

## Clean Architecture Layer Dependency Diagram

```mermaid
flowchart TD
    Angular["angular/ (Angular 21 SPA)"] -->|HTTPS + OIDC/JWT| Api["Timelimit.Api"]
    Api --> Application["Timelimit.Application"]
    Api --> ApplicationContracts["Timelimit.Application.Contracts"]
    Api --> Infrastructure["Timelimit.Infrastructure"]
    Api --> EFCore["Timelimit.EFCore"]
    Api --> Authentication["Timelimit.Authentication"]
    Authentication --> EFCore
    Authentication --> Domain["Timelimit.Domain"]
    Authentication --> DomainShared["Timelimit.Domain.Shared"]
    Infrastructure --> Domain
    Infrastructure --> ApplicationContracts
    Application --> Domain
    Application --> ApplicationContracts
    EFCore --> Domain
    EFCore --> DomainShared
    ApplicationContracts --> DomainShared
    Domain --> DomainShared
```

## Layer Responsibilities

1. **`src/Timelimit.Domain.Shared`**
   - Zero project dependencies.
   - Shared constants (`AuthConstants`, `AppConstants`), enums, error codes, and primitives shared across backend layers.
2. **`src/Timelimit.Domain`**
   - Core domain entities (`BaseEntity<TKey>`, `IAuditableEntity`, `ApplicationUser`, `ApplicationRole`), domain events, domain service interfaces, and repository contracts (`IRepository<TEntity, TKey>`, `IUnitOfWork`).
3. **`src/Timelimit.Application.Contracts`**
   - Service interfaces (`I*AppService`), DTOs, validation attributes/contracts, and RAG pipeline contracts exposed to callers.
4. **`src/Timelimit.Application`**
   - Application service implementations orchestrating domain entities, repositories, and external contracts. No EF Core or HTTP dependencies.
5. **`src/Timelimit.Infrastructure`**
   - External integrations and adapters: document parsers, text chunkers, embedding providers, vector search stores, LLM clients, file storage, caching.
6. **`src/Timelimit.EFCore`**
   - `ApplicationDbContext` (inheriting `IdentityDbContext<ApplicationUser, ApplicationRole, Guid>` with OpenIddict stores registered), `IEntityTypeConfiguration<T>` mappings, `EfRepository<TEntity, TKey>`, `UnitOfWork`, design-time `DbContextFactory`, and EF Core migrations.
7. **`src/Timelimit.Authentication`**
   - OpenIddict server & local validation registration, ASP.NET Core Identity configuration, authorization policies, token/userinfo endpoints, and development client/scope/user seeding.
8. **`src/Timelimit.Api`**
   - Web API host, DI composition root, OpenAPI, CORS (configured for `http://localhost:4200`), exception handling middleware, health endpoint, and controllers.
9. **`angular/`**
   - Angular 21 standalone frontend with `core/`, `shared/`, and `features/` folders and environment files targeting the API.

## Local Database Connection

Default connection string (`src/Timelimit.Api/appsettings.json`):

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=TimelimitRagDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

For a standalone SQL Server 2022 instance instead of LocalDB, override in `appsettings.Development.json` or user secrets:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=TimelimitRagDb;User Id=sa;Password=<YOUR_PASSWORD>;TrustServerCertificate=True;MultipleActiveResultSets=true"
}
```

### EF Core Migrations Commands

Run from repository root:

```powershell
# Add a migration
dotnet ef migrations add <MigrationName> --project src/Timelimit.EFCore --startup-project src/Timelimit.Api --output-dir Migrations

# Apply migrations to LocalDB
dotnet ef database update --project src/Timelimit.EFCore --startup-project src/Timelimit.Api
```

## Authentication Flow (OpenIddict)
- OIDC server and API validation run in the same host (`Timelimit.Api`) by default via `UseLocalServer()`.
- Endpoints registered by OpenIddict:
  - Token: `/connect/token`
  - Authorization: `/connect/authorize`
  - Logout: `/connect/logout`
  - UserInfo: `/connect/userinfo`
- Default SPA client seeded in development: `timelimit-angular` (Authorization Code flow with PKCE, redirect URI `http://localhost:4200/auth/callback`).
- See [`docs/authentication/authentication.md`](./authentication/authentication.md) for details.
