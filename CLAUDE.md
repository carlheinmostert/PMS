# PMS — Performance Management System

## Quick reference

```bash
# Build
dotnet build

# Test (all projects)
dotnet test

# Run API (dev) — always use hot reload
dotnet watch --project src/PMS.Api

# Run Blazor frontend (dev)
dotnet watch --project src/PMS.Web

# Run WhatsApp service (dev)
dotnet watch --project src/PMS.WhatsApp
```

Never use `dotnet run` during development — always `dotnet watch` for hot reload.

## Architecture

Clean Architecture with strict dependency flow:

```
Domain → Application → Infrastructure
                    → Api (presentation)
                    → Web (Blazor WASM)
                    → WhatsApp (webhook service)
```

- **Domain** — Entities, enums, interfaces. Zero external dependencies.
- **Application** — Use cases, DTOs, validators. Depends only on Domain.
- **Infrastructure** — EF Core, auth, sync providers, external services. Implements Domain/Application interfaces.
- **Api** — ASP.NET Core Web API. The single entry point for all clients.
- **Web** — Blazor WASM + MudBlazor. Talks to Api only (no direct Infrastructure access).
- **WhatsApp** — Webhook handler + conversation engine. Separate deployable service.

Do not skip layers. Blazor pages must not reference Infrastructure directly.

**HARD RULE — All clients through OpenAPI.** Every client (Blazor, WhatsApp, MCP, future integrations) must go through the API. No direct Application layer access. Non-negotiable.

## Tech stack

- .NET 10, C# 13
- Blazor WASM with MudBlazor (v9)
- ASP.NET Core Web API
- EF Core with PostgreSQL
- ClosedXML for Excel import (Sage HR sync)
- Hangfire for background jobs
- xUnit for tests
- Solution file: `PMS.slnx`

## Solution structure

```
src/
  PMS.Domain/          # Entities, enums, interfaces
  PMS.Application/     # Use cases (Commands/Queries), DTOs
  PMS.Infrastructure/  # EF Core, auth, sync, jobs
  PMS.Api/             # Controllers, middleware, Program.cs
  PMS.Web/             # Blazor WASM frontend
  PMS.WhatsApp/        # WhatsApp webhook + conversation flows
tests/
  PMS.Domain.Tests/
  PMS.Application.Tests/
  PMS.Infrastructure.Tests/
  PMS.Api.Tests/
```

## Conventions

- MudBlazor components have deep internal padding — use negative margins on the container, don't fight child element padding.
- Entities inherit from `BaseEntity` (Id, CreatedAt, UpdatedAt, IsDeleted, DeletedAt).
- Role enum uses `[Flags]`: Employee, Manager, DeptHead, HRAdmin, Executive.
- Audit logging is channel-aware (Web, WhatsApp, MCP, System).
- Employee data has split ownership: Sage owns HR fields, PMS owns performance fields.
- Full CRUD per entity — every new entity/module must ship with complete Create, Read, Update, Delete. No partial implementations.
- Soft-delete everything. 7-year default retention.
- Auth: SSO/email+password for web; phone number + 4-digit PIN for WhatsApp.
- Design decisions from brainstorming are final unless the user explicitly revisits them. Don't re-propose settled alternatives.
- All markdown files must include a table of contents.
- Only generate HTML viewers for plans and specs (not test/acceptance files — those stay as markdown in VS Code).

## Testing workflow

When the user reports test feedback (e.g., "G2 works", "S1 is broken"), just acknowledge and track it. Do NOT:
- Update the acceptance criteria document until explicitly asked
- Start debugging or investigating reported issues
- Propose fixes unprompted

The user will batch feedback across multiple messages, then say "update the acceptance criteria" when ready. Only investigate bugs when explicitly asked.

Test & acceptance criteria: `docs/superpowers/plans/2026-03-19-pms-phase1-test-acceptance.md`

## Active work

- Phase 1 (Foundation + Goals & OKRs) is in progress in worktree: `.worktrees/phase1-foundation-goals/`
- All 19 Phase 1 tasks implemented. 48 tests passing. In manual testing.
- Spec: `docs/superpowers/specs/2026-03-18-performance-management-system-design.md`
- Plan: `docs/superpowers/plans/2026-03-19-pms-phase1-foundation-goals.md`
- Test & acceptance: `docs/superpowers/plans/2026-03-19-pms-phase1-test-acceptance.md`
- ERD playground: `docs/pms-erd.html`
- Architecture playground: `docs/pms-architecture.html`
- 5 phases total. Only Phase 1 has a plan so far.
- Open bugs: BUG-3 (goals not filtered by user), BUG-4 (no redirect after goal creation)

## Design context

- 80% blue-collar workforce (WhatsApp only), 20% white-collar (web app). Both channels are first-class.
- Sage 300 People is the HR system of record — PMS syncs from it via Excel export, never writes back.
- Keep spec diagrams human-readable, no code-style naming like MethodName().
- When updating the design spec, always add a Version History entry AND regenerate the HTML viewer.
- ERD diagrams in specs must use hand-crafted inline SVGs (not mermaid). Convention: dark theme (#0d1117), module-colored borders, green PKs (#3fb950), orange FKs (#f0883e), gray dashed stubs (#6b7280) for external entities. Relationship lines must connect from the specific FK field row to the PK field row on the target entity. Multiple FKs to the same target get vertical offsets to avoid overlap. Lines must be orthogonal (H/V only), never cross entity boxes, connect perpendicular to edges, and take the shortest valid route.
- Module color convention: Foundation (#3b82f6), Goals (#10b981), Reviews (#a855f7), Feedback (#14b8a6), Competencies/PIPs (#f59e0b), WhatsApp (#f97316), Notifications (#ef4444).
- When the spec changes, check if active implementation plans need updating — prompt the user or update automatically.
- When a design proposal is approved during conversation, track it. Batch approved proposals into the spec when asked (include rationale, not just the decision).
