# Plan Mode Question Checklist & Archiving Reference

## Targeted Question Categories

Ask only questions that genuinely apply to the requested feature — keep it concise (typically 4–8 questions).

1. **Scope & Users**
   - Who uses this feature (Anonymous / Authenticated User / Admin)?
   - What is explicitly out of scope for v1?

2. **Domain & Persistence (MS SQL Server 2022 / EF Core 10)**
   - What new entities/tables or fields are required?
   - Ownership model: global, per-user, or tenant/workspace-scoped?
   - Soft delete vs. hard delete? Audit fields needed?

3. **RAG Pipeline Specifics (if relevant)**
   - Supported file formats (PDF, DOCX, TXT, MD, HTML)? Max file size?
   - Chunking strategy (fixed token size + overlap, recursive, semantic)?
   - Embedding provider & vector dimensions (OpenAI, Azure OpenAI, Ollama, local)?
   - Vector storage (SQL Server 2025/2022 strategy, external vector DB like Qdrant/pgvector, or hybrid)?
   - Retrieval parameters (top-k, similarity threshold, keyword/hybrid search, citations)?
   - Execution mode: synchronous HTTP request vs. background queue/hosted service?

4. **API & Contracts**
   - Preferred REST endpoints, pagination, filtering, and response shapes?
   - Streaming (SSE) needed for RAG answers or standard JSON?

5. **Security & OpenIddict**
   - Required roles, scopes, or policy names?
   - Input validation, file type sanitization, rate limiting?

6. **Angular 21 Frontend**
   - Route path and navigation placement?
   - Key states (upload progress, streaming indicator, empty/error states, citation viewer)?

## Archiving Convention

After implementation and verification pass:
1. Target path: `plan-archive/YYYY-MM-DD-<feature-name>-plan.md`
   - Example: `plan-archive/2026-12-21-document-upload-plan.md`
2. If the same feature has multiple iterations archived on the same day, append a suffix: `-v2-plan.md`.
3. Always place the active plan at `docs/plan.md` (never inside `docs/<feature-name>/`). Remove the active `docs/plan.md` after moving it to `plan-archive/` so only completed feature specs remain inside `docs/<feature-name>/`.
4. Always link the archived plan inside `docs/<feature-name>/<feature-name>.md` and `docs/README.md`.
