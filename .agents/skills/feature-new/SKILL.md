---
name: feature-new
description: >-
  Spec-Driven Development Plan Mode workflow for creating a new feature in Timelimit.
  Use when the user invokes /feature-new or asks to create/design a new feature.
  Loads only feature docs (does not scan the entire codebase), asks clarifying and
  architectural questions, produces a detailed feature spec and plan, waits for
  explicit user approval before coding, and archives the plan to plan-archive/
  after implementation.
---

# `/feature-new` — Spec-Driven New Feature Workflow

Follow this procedure strictly when creating any new feature in Timelimit.
Read [references/plan-workflow.md](./references/plan-workflow.md) if you need the detailed question checklist and archive instructions.

## Strict Rules
1. **Do NOT explore the entire codebase.** Load only:
   - `docs/_templates/feature-spec.template.md`
   - `docs/_templates/feature-plan.template.md`
   - `docs/architecture.md` (only if layer rules or existing endpoints are needed)
   - `docs/README.md` (to check existing feature slugs)
2. **Do NOT write or modify any source code before explicit user approval of the final plan.**
3. **Archive the plan** to `plan-archive/YYYY-MM-DD-<feature-name>-plan.md` immediately after implementation and verification.

## Steps

1. **Determine Feature Name & Slug**
   - Derive a concise kebab-case slug (e.g., `document-upload`, `rag-query`, `vector-search`).
   - Confirm the slug does not already exist in `docs/README.md`. (If it already exists, switch to updating `docs/<feature-name>/` only.)

2. **Ask Clarifying & Architectural Questions (Plan Mode Phase 1)**
   - Before drafting the final plan, ask targeted questions using `ask_question` (for clear choices) and/or a concise numbered list covering:
     - Scope & acceptance criteria
     - Data model / entities / relationships
     - API contracts & auth/roles/scopes
     - RAG / Infrastructure choices (parsers, chunking, embeddings, vector store, LLM, async vs sync)
     - Angular UI routes & UX states
     - Edge cases & non-goals
   - **Stop and wait for the user's answers.**

3. **Create Detailed Spec & Plan (Plan Mode Phase 2)**
   - After receiving answers, create:
     - `docs/<feature-name>/<feature-name>.md` using `docs/_templates/feature-spec.template.md`
     - `docs/plan.md` using `docs/_templates/feature-plan.template.md` (**always directly in `docs/`, never inside `docs/<feature-name>/`**)
   - Incorporate **every** user decision explicitly in both files.
   - Keep the implementation strictly aligned with Clean Architecture layers (`Domain.Shared`, `Domain`, `Application.Contracts`, `Application`, `Infrastructure`, `EFCore`, `Authentication`, `Api`, `angular/`) and SOLID principles.

4. **Present Final Plan & Wait for Approval (Hard Gate)**
   - Share a concise summary and clickable links to `docs/<feature-name>/<feature-name>.md` and `docs/plan.md`.
   - Ask the user to approve (or request edits).
   - **Do NOT touch any code files until the user explicitly approves.**

5. **Implement the Approved Plan**
   - Only after explicit approval: update `plan.md` status to `Approved` with date.
   - Implement strictly the approved checklist and file list. Only read source files explicitly listed in the plan or owned by the feature.

6. **Write & Run Backend Unit + Integration Tests**
   - Write unit tests and integration tests under `tests/`, referencing every `AC-*` acceptance criterion in `plan.md` as a fact.
   - Run `dotnet build Timelimit.sln`, `dotnet test Timelimit.sln`, and `npm --prefix angular run build` (if frontend files changed).
   - If any test fails, fix the code and/or tests and rerun until all tests pass. Do **not** update docs until tests pass.

7. **Migration Gate (If Required)**
   - Only after all tests pass: create the EF Core migration (`dotnet ef migrations add ...`), then **stop and ask the user for explicit approval before applying/running `dotnet ef database update`**.

8. **Update Docs & Archive Plan (On Successful Run Only)**
   - Move `docs/plan.md` to `plan-archive/YYYY-MM-DD-<feature-name>-plan.md` and set its status to `Implemented & Archived`.
   - Update `docs/<feature-name>/<feature-name>.md`: set `Status: Implemented`, record `Files Owned by This Feature`, add archive link under `Archive References`, and append a `Change Log` row.
   - Add/update the feature row in `docs/README.md`.
