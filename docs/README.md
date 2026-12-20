# Documentation Index

This repository uses **Spec-Driven Development (SDD)**. Each feature has its own folder under `docs/<feature-name>/` containing a detailed `<feature-name>.md` specification.

> **Context Rule:** When creating or updating a feature, load **only** that feature's folder under `docs/<feature-name>/` (and `docs/architecture.md` when layer placement rules are needed). Do not explore the entire codebase.

## Quick Links
- [Architecture Guide](./architecture.md)
- [Plan Mode Workflow](./plan-workflow.md)
- [Feature Spec Template](./_templates/feature-spec.template.md)
- [Feature Plan Template](./_templates/feature-plan.template.md)
- [Archived Plans](../plan-archive/README.md)
- New feature skill: `/feature-new` ([SKILL.md](../.agents/skills/feature-new/SKILL.md))

## Feature Index

| Feature | Folder | Status | Description | Last Archived Plan |
| --- | --- | --- | --- | --- |
| Project Setup | [`docs/project-setup/`](./project-setup/project-setup.md) | Implemented | Clean Architecture .NET 10 solution, Angular 21 app, LocalDB connection, SDD & Plan Mode workflow | [2026-12-20-project-setup-plan.md](../plan-archive/2026-12-20-project-setup-plan.md) |
| Authentication | [`docs/authentication/`](./authentication/authentication.md) | Baseline Scaffolded | OpenIddict + ASP.NET Core Identity baseline setup (server, validation, EF Core stores, seed worker) | *(baseline setup)* |
