# Feature Spec: <Feature Name>

- **Feature Slug:** `<feature-name>`
- **Status:** Draft | In Planning | Approved | Implemented
- **Owner:** <Owner>
- **Created:** YYYY-MM-DD
- **Last Updated:** YYYY-MM-DD

## 1. Overview
<Concise description of what this feature does and why it exists in the Document Retrieval RAG system.>

## 2. Goals & Non-Goals
### Goals
- <Goal 1>
- <Goal 2>

### Non-Goals
- <Explicitly out of scope item>

## 3. User Stories & Acceptance Criteria
- **US-1:** As a <role>, I want <capability>, so that <benefit>.
  - [ ] <Testable acceptance criterion>

## 4. Architectural Decisions
| Decision | Choice | Rationale |
| --- | --- | --- |
| <Topic> | <Chosen approach> | <Why> |

## 5. Layer-by-Layer Design
> Only fill in sections touched by this feature. Mark unaffected layers as `N/A`.

### 5.1 Domain Shared (`Timelimit.Domain.Shared`)
- Constants, enums, error codes.

### 5.2 Domain (`Timelimit.Domain`)
- Entities, aggregate roots, value objects, domain events, repository/domain service interfaces.

### 5.3 Application Contracts (`Timelimit.Application.Contracts`)
- Service interfaces (`I*AppService`), DTOs, request/response schemas.

### 5.4 Application (`Timelimit.Application`)
- Use cases, orchestration logic, validation, mapping.

### 5.5 Infrastructure (`Timelimit.Infrastructure`)
- External adapters (document parsers, chunking, embeddings, vector store, LLM, storage).

### 5.6 EFCore (`Timelimit.EFCore`)
- `DbSet<T>` additions, entity configurations, indexes, migrations, seed data.

### 5.7 Authentication & Authorization (`Timelimit.Authentication`)
- Required roles, policies, scopes, resource ownership rules.

### 5.8 API Endpoints (`Timelimit.Api`)
| Method | Route | Auth Policy | Request DTO | Response DTO | Notes |
| --- | --- | --- | --- | --- | --- |
| | | | | | |

### 5.9 Angular Frontend (`angular/`)
- Routes, standalone components, services, state/signals, UI states (loading/empty/error).

## 6. Edge Cases & Error Handling
- <Edge case and expected behavior>

## 7. Security & Performance Considerations
- <Validation, rate limits, file size limits, query indexing, token/data isolation>

## 8. Testing Strategy
- Unit tests:
- Integration tests:
- Manual verification:

## 9. Files Owned by This Feature
> Keep this list current so future updates know which files to inspect without scanning the entire codebase.
- Backend:
  - `<path>`
- Frontend:
  - `<path>`

## 10. Archive References
- <Link to `plan-archive/YYYY-MM-DD-<feature-name>-plan.md` once implemented>

## 11. Change Log
| Date | Change | Plan Archive |
| --- | --- | --- |
| YYYY-MM-DD | Initial spec created | — |
