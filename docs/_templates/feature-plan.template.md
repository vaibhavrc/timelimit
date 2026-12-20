# Implementation Plan: <Feature Name>

- **Feature Spec:** [`<feature-name>.md`](./<feature-name>/<feature-name>.md)
- **Status:** Pending Approval <!-- Pending Approval | Approved | Implemented & Archived -->
- **Created:** YYYY-MM-DD
- **Approved On:** —
- **Implemented On:** —

## 1. Summary
<Short summary of the planned change.>

## 2. Clarifications & Architectural Decisions
| # | Question | User Answer / Decision |
| --- | --- | --- |
| 1 | <Question asked in Plan Mode> | <Answer incorporated> |

## 3. Acceptance Criteria (Factual Test Basis)
> Derived directly from user prompts and decisions. Unit and integration tests MUST reference these IDs as facts.
- **AC-01:** <Concrete, testable fact>

## 4. Layer-by-Layer Implementation Checklist
> Only include affected layers.

### Domain Shared (`src/Timelimit.Domain.Shared`)
- [ ] <Task>

### Domain (`src/Timelimit.Domain`)
- [ ] <Task>

### Application Contracts (`src/Timelimit.Application.Contracts`)
- [ ] <Task>

### Application (`src/Timelimit.Application`)
- [ ] <Task>

### Infrastructure (`src/Timelimit.Infrastructure`)
- [ ] <Task>

### EFCore (`src/Timelimit.EFCore`)
- [ ] <Task>
- [ ] Create and apply EF Core migration (if schema changed)

### Authentication (`src/Timelimit.Authentication`)
- [ ] <Task>

### API (`src/Timelimit.Api`)
- [ ] <Task>

### Angular (`angular/`)
- [ ] <Task>

### Tests (`tests/`)
- [ ] Write unit tests covering relevant `AC-*` criteria
- [ ] Write integration tests covering relevant `AC-*` criteria

## 5. Planned File Changes
| Action | Path | Purpose |
| --- | --- | --- |
| Create / Modify | `<path>` | <Why> |

## 6. Verification & Migration Gate
- [ ] `dotnet build Timelimit.sln`
- [ ] `dotnet test Timelimit.sln` (fix code/tests and rerun until all pass)
- [ ] `npm --prefix angular run build` (if applicable)
- [ ] **Migration Required?** Yes / No — if Yes: run tests first, create migration only after green tests, and obtain explicit user approval before running `dotnet ef database update`

## 7. Approval Gate
- [ ] **User explicitly approved this plan before any code changes began.**

## 8. Post-Implementation Archive Checklist (On Successful Test Run Only)
- [ ] Move this file to `plan-archive/YYYY-MM-DD-<feature-name>-plan.md`
- [ ] Update `docs/<feature-name>/<feature-name>.md` status to `Implemented` and add archive link
- [ ] Update `docs/README.md` feature index
