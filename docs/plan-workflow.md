# Plan Mode Workflow (Spec-Driven Development)

This workflow governs **every** new feature and feature update in Timelimit.

## Golden Rules
1. **Load ONLY Feature Docs:** Never scan or explore the entire codebase during planning or updates. Load only `docs/<feature-name>/` (plus `docs/_templates/` for new features and `docs/architecture.md` if layer placement rules are needed).
2. **Always Clarify Before Planning:** Ask clarifying questions and architectural decision questions before finalizing the plan.
3. **Hard Approval Gate:** **Never write or edit implementation code until the user explicitly approves the final plan.**
4. **Acceptance Criteria as Facts:** Every `plan.md` must list numbered, factual acceptance criteria (`AC-01`, `AC-02`, ...) derived directly from the user's prompts and decisions. Backend unit and integration tests MUST reference these acceptance criteria as facts.
5. **Mandatory Backend Test Loop:** After implementation, write and run backend unit tests and integration tests (`tests/`). If any test fails, fix the code and/or tests and rerun until green. **Do NOT update docs or archive the plan until all tests pass.**
6. **Migration Approval Gate:** If a feature requires an EF Core migration, **run all tests first**. Only after tests pass may you **create** the migration (`dotnet ef migrations add`). **NEVER apply/run a migration (`dotnet ef database update`) without explicit user approval.**
7. **Always Archive After Verification:** After tests pass (and any approved migration is applied), update the feature docs and move `docs/plan.md` to `plan-archive/YYYY-MM-DD-<feature-name>-plan.md`.

## Workflow Steps

```mermaid
flowchart LR
    A["1. Load Feature Docs Only"] --> B["2. Ask Clarifying & Architectural Questions"]
    B --> C["3. Wait for User Answers"]
    C --> D["4. Write Spec, ACs & Final plan.md"]
    D --> E{"5. User Approves Plan?"}
    E -->|No / Changes requested| B
    E -->|Yes| F["6. Implement Approved Plan"]
    F --> G["7. Write Backend Unit & Integration Tests"]
    G --> H{"8. Run Tests & Builds"}
    H -->|Fail| I["Fix Code / Tests"]
    I --> H
    H -->|Pass| J{"9. Migration Required?"}
    J -->|No| L["11. Update Docs & Archive plan.md"]
    J -->|Yes| K["Create Migration -> Ask User Approval to Run"]
    K --> L
```

### Step 1 — Load Scoped Context
- **New feature:** Read `docs/_templates/feature-spec.template.md` and `docs/_templates/feature-plan.template.md` (and `docs/architecture.md` if needed). Create `docs/<feature-name>/`.
- **Existing feature update:** Read only `docs/<feature-name>/<feature-name>.md` (and any sub-docs inside that feature folder).

### Step 2 — Ask Questions for Clarifications & Architectural Decisions
Ask concise, focused questions covering:
- **Functional scope:** Core behavior, inputs/outputs, explicit non-goals.
- **Data & Domain model:** New entities, relationships, retention/deletion rules, indexing.
- **API & Contracts:** Endpoints, DTO shapes, pagination/filtering, error handling.
- **Auth & Security:** Required roles/policies/scopes, multi-tenancy or per-user ownership.
- **RAG / Infrastructure specifics (if applicable):** Document formats, chunking strategy, embedding model/dimensions, vector storage, top-k retrieval, citations, LLM provider.
- **Frontend (Angular 21):** Routes, views, state management, loading/error states.
- **Architectural trade-offs:** Sync vs. async/background processing, caching, external dependencies.

### Step 3 — Incorporate Answers into Spec & Plan
- Create or update `docs/<feature-name>/<feature-name>.md` with full details.
- Create `docs/plan.md` (always directly in `docs/`, **never** inside `docs/<feature-name>/`) containing:
  - Clarifications & architectural decisions Q&A table
  - **Acceptance Criteria (`AC-*`)** derived directly from the user's prompts and decisions (treated as facts for tests)
  - Layer-by-layer implementation checklist (only affected layers)
  - Backend unit & integration test checklist (referencing `AC-*` IDs)
  - Exact files to create/modify
  - Migration requirement note (Yes/No — never run without approval)
  - Verification plan
  - Approval Gate status (`Pending Approval`)

### Step 4 — Present Final Plan & Stop
Present a concise summary of the final plan and links to both `docs/<feature-name>/<feature-name>.md` and `docs/plan.md`. **Stop and wait for explicit user approval.**

### Step 5 — Implement (Only After Approval)
- Mark the plan status as `Approved` and record the approval date.
- Execute only the approved files and changes, adhering strictly to Clean Architecture dependencies and SOLID principles.
- Do not touch unrelated features or files.

### Step 6 — Write Backend Unit & Integration Tests
- Add/update backend unit tests and integration tests under `tests/`.
- Each test must map to and treat the `AC-*` acceptance criteria in `plan.md` as facts (include the `AC-*` ID in test names, comments, or traits).

### Step 7 — Run Tests & Builds (Fix & Rerun Loop)
- Run `dotnet build Timelimit.sln`.
- Run `dotnet test Timelimit.sln`.
- Run `npm --prefix angular run build` (if frontend changed).
- **If any test or build fails:** diagnose, correct the code and/or tests, and rerun until all tests pass.
- **Do NOT update docs or create migrations before the test run passes.**

### Step 8 — Migration Gate (Only If Schema Changed)
- Only **after** Step 7 passes completely:
  1. Generate the migration (`dotnet ef migrations add <MigrationName> --project src/Timelimit.EFCore --startup-project src/Timelimit.Api --output-dir Migrations`).
  2. **Stop and ask the user for explicit approval before applying the migration.**
  3. **Do NOT run `dotnet ef database update` without explicit user approval.**

### Step 9 — Update Docs & Archive the Plan (Only On Successful Run)
- Only after tests pass (and any required migration approval is resolved):
  - Move `docs/plan.md` to `plan-archive/YYYY-MM-DD-<feature-name>-plan.md` (use the actual date and slug).
  - Update `docs/<feature-name>/<feature-name>.md`:
    - Set `Status: Implemented`
    - Record `Files Owned by This Feature`, test results, and link the archived plan in `Archive References` and `Change Log`.
  - Update the feature index table in `docs/README.md`.
