# Feature Spec: Project Setup

- **Feature Slug:** `project-setup`
- **Status:** Implemented
- **Owner:** Team
- **Created:** 2026-12-20
- **Last Updated:** 2026-12-20

## 1. Overview
Initial Clean Architecture scaffolding for the **Timelimit** Document Retrieval RAG system using .NET 10, Angular 21, MS SQL Server 2022 / LocalDB, OpenIddict, and Spec-Driven Development (SDD) with mandatory Plan Mode workflow.

## 2. Goals & Non-Goals
### Goals
- Create `Timelimit.sln` with 8 Clean Architecture projects following SOLID principles:
  - `Timelimit.Domain.Shared`
  - `Timelimit.Domain`
  - `Timelimit.Application.Contracts`
  - `Timelimit.Application`
  - `Timelimit.Infrastructure`
  - `Timelimit.EFCore`
  - `Timelimit.Authentication`
  - `Timelimit.Api`
- Configure MS SQL LocalDB connection string (`DefaultConnection`) and design-time EF Core factory.
- Scaffold Angular 21 standalone frontend in `angular/` with environment configuration pointing to the API.
- Establish SDD docs (`docs/`), Plan Mode workflow, `/feature-new` skill, `AGENTS.md` context rules, and `plan-archive/`.

### Non-Goals
- Implementing RAG ingestion, chunking, embedding, vector search, or query endpoints (to be created via `/feature-new`).
- Building user registration/login UI screens (to be designed in `authentication` feature plan).

## 3. Architectural Decisions
| Decision | Choice | Rationale |
| --- | --- | --- |
| Solution Format | Classic `Timelimit.sln` | Broad compatibility with Visual Studio, Rider, and VS Code |
| Auth Framework | OpenIddict 7.10.1 + ASP.NET Core Identity 10.0.16 | Modern OIDC/OAuth 2.0 server & validation targeting .NET 10 |
| Local Database | MS SQL LocalDB (`(localdb)\mssqllocaldb`, `TimelimitRagDb`) | Matches installed local MSSQL instance; easy override for SQL Server 2022 |
| Frontend | Angular 21 standalone app in `angular/` | Matches requested stack and Angular CLI 21.2.2 |
| Context Control | `AGENTS.md` + `/feature-new` skill | Enforces scoped doc loading and approval gate before coding |

## 4. Files Owned by This Feature
- Solution & Rules: `Timelimit.sln`, `AGENTS.md`, `.gitignore`
- Backend projects under `src/`: `Timelimit.*`
- Frontend: `angular/`
- SDD infrastructure: `docs/README.md`, `docs/architecture.md`, `docs/plan-workflow.md`, `docs/_templates/`, `.agents/skills/feature-new/`, `plan-archive/`

## 5. Archive References
- [2026-12-20-project-setup-plan.md](../../plan-archive/2026-12-20-project-setup-plan.md)

## 6. Change Log
| Date | Change | Plan Archive |
| --- | --- | --- |
| 2026-12-20 | Initial Clean Architecture, Angular 21, OpenIddict baseline, LocalDB, and SDD workflow setup | [2026-12-20-project-setup-plan.md](../../plan-archive/2026-12-20-project-setup-plan.md) |
