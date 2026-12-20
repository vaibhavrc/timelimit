# Timelimit — Project Rules (Spec-Driven Development)

This is a **Document Retrieval RAG system** built with:
- **Backend:** .NET 10 ASP.NET Core Web API (`Timelimit.sln`)
- **Frontend:** Angular 21 (standalone components, `angular/`)
- **Database:** MS SQL Server 2022 / LocalDB (`(localdb)\mssqllocaldb`, database `TimelimitRagDb`)
- **Authentication:** OpenIddict + ASP.NET Core Identity
- **Architecture:** Clean Architecture following SOLID principles

## Layer Structure & Allowed Dependencies

| Project / Folder | Responsibility | May Reference |
| --- | --- | --- |
| `src/Timelimit.Domain.Shared` | Constants, enums, error codes, shared primitives | *(none)* |
| `src/Timelimit.Domain` | Entities, aggregate roots, domain events, repository & domain service interfaces | `Domain.Shared` |
| `src/Timelimit.Application.Contracts` | Application service interfaces (`I*AppService`), DTOs, request/response models | `Domain.Shared` |
| `src/Timelimit.Application` | Use-case orchestration, application services, mapping | `Domain`, `Application.Contracts` |
| `src/Timelimit.Infrastructure` | External adapters (RAG parsing/chunking/embedding/LLM/vector store, file storage, caching) | `Domain`, `Application.Contracts` |
| `src/Timelimit.EFCore` | `ApplicationDbContext`, entity configurations, repository implementations, migrations, seeders | `Domain`, `Domain.Shared` |
| `src/Timelimit.Authentication` | OpenIddict server/validation setup, Identity config, auth endpoints, client/scope seeding | `Domain`, `Domain.Shared`, `EFCore` |
| `src/Timelimit.Api` | Composition root, controllers, middleware, OpenAPI, CORS, appsettings | `Application`, `Application.Contracts`, `Infrastructure`, `EFCore`, `Authentication` |
| `angular/` | Angular 21 standalone frontend | HTTP API only |

### SOLID & Clean Architecture Rules
- **Dependency Inversion:** Business logic in `Application` and `Domain` depends on abstractions/interfaces, never on EF Core, HTTP, or provider SDKs.
- **Single Responsibility:** Keep controllers thin (delegate to `Application.Contracts` services); keep one entity configuration per file in `EFCore/Configurations/`.
- **Open/Closed:** RAG components (parsers, chunkers, embedders, retrievers, LLMs) must be registered behind interfaces in `Application.Contracts` or `Domain` and implemented in `Infrastructure`.
- **Interface Segregation:** Prefer focused interfaces (`IReadRepository`, `IDocumentParser`, `IEmbeddingGenerator`) over monolithic ones.
- **No Circular References:** Never violate the dependency table above.

## Spec-Driven Development (SDD) — Mandatory Context Rule

1. **Feature docs live in `docs/<feature-name>/`**, with a detailed `<feature-name>.md` specification file per feature.
2. **Scoped Context Loading (Critical):** When creating or updating a feature, **load ONLY that feature's docs** (`docs/<feature-name>/`) and, if creating a new feature, `docs/_templates/` and `docs/architecture.md` (only if cross-cutting layer rules are needed).
   - **DO NOT explore or scan the entire codebase** when planning or updating a feature. Only open specific source files listed in the feature doc or directly touched by the approved plan.
3. For creating any new feature, use the `/feature-new` skill (`.agents/skills/feature-new/SKILL.md`).

## Plan Mode & Approval Gate — Mandatory Workflow

For **every** feature creation or significant feature update:

1. **Enter Plan Mode** (see `docs/plan-workflow.md`):
   - Load only the relevant feature docs (never scan the whole codebase).
   - Identify ambiguities, edge cases, and architectural decisions.
2. **Ask Clarifying Questions:**
   - Ask the user concise questions covering requirements, data model, API contracts, auth/permissions, RAG behavior, UI UX, and architectural trade-offs.
   - Wait for the user's answers before finalizing the plan.
3. **Incorporate Answers & Present Final Plan:**
   - Update `docs/<feature-name>/<feature-name>.md` (spec) and write `docs/plan.md` (active implementation plan — **always in `docs/`, never inside a feature folder**) incorporating every answer.
   - Present the final plan summary clearly to the user.
4. **Hard Approval Gate:**
   - **DO NOT write or modify any application code until the user explicitly approves the plan.**
5. **Implement, Test & Verify:**
   - Execute only the approved plan, keeping changes within the specified Clean Architecture layers.
   - Write backend **unit tests** and **integration tests** under `tests/`, referencing the plan's `AC-*` acceptance criteria as facts.
   - Run `dotnet build Timelimit.sln`, `dotnet test Timelimit.sln`, and `npm --prefix angular run build` (when frontend changed).
   - If any test fails, fix the code/tests and rerun until all tests pass. **Do not update docs until tests pass.**
   - **Migration Gate:** If a migration is required, run tests first; only after tests pass, create the migration and **ask the user for explicit approval before running `dotnet ef database update`.**
6. **Update Docs & Archive the Plan (On Successful Run Only):**
   - After implementation and tests succeed, **move** `docs/plan.md` to `plan-archive/YYYY-MM-DD-<feature-name>-plan.md`.
   - Update `docs/<feature-name>/<feature-name>.md` (status → `Implemented`, add link to archived plan in its Change Log / Archive References) and update `docs/README.md`.
