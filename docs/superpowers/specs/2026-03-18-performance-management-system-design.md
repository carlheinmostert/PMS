# Performance Management System -- Design Spec

## Version History
[^ toc](#table-of-contents)

| Version | Date | Summary |
|---------|------|---------|
| 1.0 | 2026-03-18 | Initial spec: [Architecture](#architecture), [Data Model](#data-model), [Notifications](#notifications), [State Machines](#state-machines), [Web Frontend Design](#web-frontend-design), [WhatsApp Channel Design](#whatsapp-channel-design), [Sage Integration](#sage-integration), [Phased Delivery](#phased-delivery), [API Versioning & OpenAPI](#api-versioning--openapi), [MCP Server](#mcp-server-ai-tool-access), [Testing Strategy](#testing-strategy) |
| 1.1 | 2026-03-18 | Spec review findings: added audit trail details to [Data Model](#data-model), WhatsApp security (PIN hashing, rate limiting) in [WhatsApp Channel Design](#whatsapp-channel-design), [Notification](#notifications) entity and [Delivery Strategy](#delivery-strategy) |
| 1.2 | 2026-03-19 | **Background Job Engine (Hangfire):** Added new [Background Job Engine](#background-job-engine) subsection under Architecture -- job categories, 9 registered jobs, file structure, dashboard access, phased rollout. Updated [Tech Stack](#tech-stack) table, [System Flow](#system-flow) diagram, [Clean Architecture](#clean-architecture) diagram. Replaced generic "background worker" references with named Hangfire jobs in [Delivery Strategy](#delivery-strategy), [Continuous Feedback](#continuous-feedback), [ConversationSession States](#conversationsession-states), and [Sync Strategy](#sync-strategy). Updated [Phased Delivery](#phased-delivery) Phase 1 to include Hangfire setup. |
| 1.3 | 2026-03-19 | **Data Model Tables & Business Rules:** Rewrote all entity definitions from bullet lists to attribute tables. Added status-based editability columns (Draft/Active/Completed/etc.) showing which fields are Editable, Read-only, or Hidden per status. Added [Goal](#goal) Weight attribute (0-100, default 100). Added status transition tables and validation rules for [Goal](#goal), [ReviewCycle](#reviewcycle), [Review](#review), [FeedbackRequest](#feedback-request), [PIP](#pip), [PeerNomination](#peer-nomination). Collection attributes now reference child entities by name with links. Enum types now show values inline. Added business rule notes per entity. Documented [Entity Page Pattern](#entity-page-pattern): unified View/Edit/New component per entity with breadcrumb navigation and status-based field locking. |
| 1.4 | 2026-03-19 | Added enum string serialization (`JsonStringEnumConverter`) rule to [OpenAPI Documentation](#openapi-documentation). Expanded [Goal](#goal) progress modes (auto-calculated vs manual slider). Added [Key Result Input by Unit Type](#key-result-input-by-unit-type) table to [Entity Page Pattern](#entity-page-pattern) -- rendering rules per Unit (Percentage/Number/Currency/Boolean). |
| 1.5 | 2026-03-19 | **Roadmap Parking Lot:** Added new [Roadmap Parking Lot](#roadmap-parking-lot) section with 5 deferred features: [Goal Cascading](#goal-cascading), [Department Hierarchy Navigation](#department-hierarchy-navigation), [Direct Sage API Integration](#direct-sage-api-integration), [MCP Server](#mcp-server-ai-tool-access), [LMS](#learning-management-system-lms). Annotated deferred data model fields (`Goal.ParentGoalId`, `Goal.Type`, `Department.ParentDepartmentId`) with links to parking lot items. Added [Goal Period Filtering](#goal-period-filtering) -- deferred `Goal.PeriodStart` and `Goal.PeriodEnd`. |
| 1.6 | 2026-03-19 | Added concrete sidebar navigation structure with per-item role visibility to [Role-Based UI Adaptation](#role-based-ui-adaptation). Defined nav groups (Organisation, Goals, Administration) with routes and role restrictions. Added future phase nav items. |
| 1.7 | 2026-03-19 | Integrated state machine diagrams into [Data Model](#data-model) entity sections. Moved mermaid state diagrams from the standalone [State Machines] section to inline with each entity: [Goal](#goal), [ReviewCycle](#reviewcycle), [Review](#review), [FeedbackRequest](#feedback-request), [PIP](#pip), [ConversationSession](#conversationsession). Removed the standalone State Machines section. |
| 1.8 | 2026-03-19 | Consolidated Status Transitions tables and State Diagrams into single "State Diagram" sections per entity -- diagram first, then transition table, then descriptions. Applied to [Goal](#goal), [ReviewCycle](#reviewcycle), [Review](#review), [FeedbackRequest](#feedback-request), [PIP](#pip), [ConversationSession](#conversationsession). |
| 1.9 | 2026-03-19 | **Data Sync Redesign -- Two Separate Features:** Split [Sage Integration](#sage-integration) into [PMS Bulk Edit](#pms-bulk-edit) (export with internal Id, edit Role/PhoneNumber/PreferredChannel, no deactivation) and [Sage Import](#sage-import) (existing SageId-based sync with deactivation, reserved for future Sage connection). Updated [Sync Architecture](#sync-architecture) diagram, [Sync Process](#sync-process) with separate flow diagrams per feature. Renamed field ownership sections: [Synced Fields (Sage-Owned)](#synced-fields-sage-owned-read-only-in-pms) and [PMS-Owned Fields (Editable via Bulk Edit)](#pms-owned-fields-editable-via-bulk-edit). Removed dummy Sage IDs from seed data. |
| 2.0 | 2026-03-20 | **ERD Restructure:** Replaced single monolithic ERD with a master overview diagram (entity names and relationships only, no fields) plus per-section focused ERDs with full field details. Updated built entities (Employee, Department, SageSync, Goal, KeyResult, ConversationSession, MessageLog, Notification) to match actual code. Added interactive ERD playground link. |
| 2.1 | 2026-03-20 | **Master ERD Visual Upgrade:** Replaced mermaid master ERD with hand-crafted inline SVG diagram featuring color-coded module grouping boxes, entity relationship lines with cardinality labels, cross-module dashed connectors, and a color legend. Dark theme matches HTML viewer. |
| 2.2 | 2026-03-20 | **Per-Section ERD Visual Upgrade:** Replaced all 8 per-section mermaid erDiagram blocks with hand-crafted inline SVGs matching the master ERD visual style. Each SVG shows full entity boxes with all fields (PK green, FK orange), stub entities as gray dashed boxes, relationship lines with cardinality labels, and module-colored headers. Dark theme (#0d1117) with responsive wrapper. Sections updated: [Foundation](#foundation-entities), [Goals & OKRs](#goals--okrs), [Performance Reviews](#performance-reviews), [Continuous Feedback](#continuous-feedback), [Competency Frameworks](#competency-frameworks), [PIPs](#performance-improvement-plans-pips), [WhatsApp](#whatsapp-channel-entities), [Notifications](#notifications). |
| 2.3 | 2026-03-20 | **ERD Field-Level Relationship Lines:** Updated all 8 per-section SVG ERDs so relationship lines connect from the specific FK field row in the source entity to the PK/target field row in the destination entity, instead of generic edge points. Self-referencing relationships (Employee.ManagerId, Department.ParentDepartmentId, Goal.ParentGoalId) now curve from the FK row to the Id row. Multi-FK connections to the same stub entity (e.g., Review.EmployeeId + ReviewerId both pointing to Employee) use slight vertical offsets on the target side to avoid overlap. Bezier curves used for long-distance vertical connections. Cardinality labels repositioned to line midpoints. |
| 2.4 | 2026-03-21 | **Feature Specifications Index:** Added new [Feature Specifications](#feature-specifications) section as central index for detailed feature design documents. First entry: [Organogram](2026-03-21-organogram-design.md) -- interactive org chart with combined department/employee view, semantic zoom, and d3-org-chart integration. |
| 2.5 | 2026-03-22 | **Feature Specifications:** Added [CRUD Entity Form Standard](2026-03-22-crud-entity-form-standard.md) spec -- three reusable relationship editing patterns (EntitySelector, InlineChildEditor, RelatedCollection), Sage override UX, and `.pms-form` styling standard. |
| 2.6 | 2026-03-22 | **CRUD Entity Form Standard Implementation:** All 10 tasks completed -- `.pms-form` CSS standard, three reusable components (EntitySelector, InlineChildEditor, RelatedCollection), API search enhancements (`?search=` on employees/departments/goals), expanded DTOs (GoalSummaryDto, DepartmentSummaryDto, ChildDepartments, ChildGoals, ParentGoal), refactored Employee/Department/Goal detail pages. **ERD Playground:** Sage-synced fields marked with `<<sage>>` stereotype in amber, minimap viewport navigator added (drag, click-to-navigate, scroll-to-zoom). |

## Table of Contents

- [Version History](#version-history)
- [Overview](#overview)
- [Goals](#goals)
- [Non-Goals](#non-goals)
- [User Roles](#user-roles)
- [Architecture](#architecture)
  - [Tech Stack](#tech-stack)
  - [Clean Architecture](#clean-architecture)
  - [System Flow](#system-flow)
  - [Background Job Engine](#background-job-engine)
- [Feature Specifications](#feature-specifications)
- [Data Model](#data-model)
  - [Entity Relationship Diagram](#entity-relationship-diagram)
  - [Foundation Entities](#foundation-entities)
  - [Goals & OKRs](#goals--okrs)
  - [Performance Reviews](#performance-reviews)
  - [Continuous Feedback](#continuous-feedback)
  - [Competency Frameworks](#competency-frameworks)
  - [Performance Improvement Plans (PIPs)](#performance-improvement-plans-pips)
  - [WhatsApp Channel Entities](#whatsapp-channel-entities)
- [Notifications](#notifications)
  - [Notification Triggers](#notification-triggers)
  - [Delivery Strategy](#delivery-strategy)
- [Web Frontend Design](#web-frontend-design)
  - [Design Principles](#design-principles)
  - [Colour Palette](#colour-palette)
  - [Dashboard (Home)](#dashboard-home)
  - [Theming](#theming)
  - [Role-Based UI Adaptation](#role-based-ui-adaptation)
  - [Component Library](#component-library)
  - [Entity Page Pattern](#entity-page-pattern)
- [WhatsApp Channel Design](#whatsapp-channel-design)
  - [Authentication](#authentication)
  - [Conversation Flows](#conversation-flows)
  - [Conversation Engine](#conversation-engine)
- [Sage Integration](#sage-integration)
  - [Sync Architecture](#sync-architecture)
  - [PMS Bulk Edit](#pms-bulk-edit)
  - [Sage Import](#sage-import)
  - [Sync Strategy](#sync-strategy)
  - [Sync Process](#sync-process)
  - [Synced Fields (Sage-Owned, Read-Only in PMS)](#synced-fields-sage-owned-read-only-in-pms)
  - [PMS-Owned Fields (Editable via Bulk Edit)](#pms-owned-fields-editable-via-bulk-edit)
  - [Data Retention](#data-retention)
- [Analytics & Reporting (Phase 5)](#analytics--reporting-phase-5)
- [Phased Delivery](#phased-delivery)
- [API Versioning & OpenAPI](#api-versioning--openapi)
  - [OpenAPI Documentation](#openapi-documentation)
- [MCP Server (AI Tool Access)](#mcp-server-ai-tool-access)
- [Roadmap Parking Lot](#roadmap-parking-lot)
  - [Goal Cascading](#goal-cascading)
  - [Department Hierarchy Navigation](#department-hierarchy-navigation)
  - [Goal Period Filtering](#goal-period-filtering)
  - [Direct Sage API Integration](#direct-sage-api-integration)
  - [MCP Server (parking lot)](#mcp-server-ai-tool-access-1)
  - [Learning Management System](#learning-management-system-lms)
- [Testing Strategy](#testing-strategy)

## Overview
[^ toc](#table-of-contents)

A Human Performance Management System (PMS) for an enterprise company with 1000+ employees. The system serves a workforce that is 80% blue collar (smartphone/WhatsApp only) and 20% white collar (laptop/web browser). Sage is the system of record for employee and department data.

The HR Director needs the system usable within weeks, so it will be delivered as a phased MVP: foundation and core modules first, additional modules added weekly.

## Goals
[^ toc](#table-of-contents)

- Provide a unified performance management platform accessible to all employees regardless of device
- Support full employee participation via two channels: web application and WhatsApp
- Integrate with Sage as the single source of truth for employee and org structure data
- Enable configurable review cycles with 360-degree feedback perspectives
- Deliver measurable goals (OKRs), continuous feedback, competency tracking, and PIPs
- Give HR Admins and Executives visibility into org-wide performance through analytics

## Non-Goals
[^ toc](#table-of-contents)

- Payroll or compensation management (stays in Sage)
- Learning Management System (LMS) -- may be a future addition
- Recruitment or onboarding workflows
- Time and attendance tracking

## User Roles
[^ toc](#table-of-contents)

Five-tier role model with hierarchical visibility:

| Role | Access | Channel |
|------|--------|---------|
| **Employee** | Own goals, reviews, feedback, competencies | Web or WhatsApp |
| **Manager** | Everything for direct reports + own data | Web or WhatsApp |
| **Department Head** | Everything for their department | Web (primary) |
| **HR Admin** | Full system access, configuration, all employee data | Web only |
| **Executive** | Org-wide analytics and dashboards, read-only | Web only |

Access control: Managers see their direct reports. HR Admin sees everyone. Department Heads see their department. Executives see aggregate data.

Department Head status is derived from `Department.HeadId`, not from Employee.Role. This means a Manager who is also a Department Head gets both permission scopes. The Role flags enum handles other multi-role cases (e.g., an HR Admin who is also a Manager).

## Architecture
[^ toc](#table-of-contents)

> **Summary**
>
> This section describes the technology choices behind the system and how all the pieces are structured. It covers which tools are used to build the web app, the WhatsApp channel, and the backend server, as well as how they all connect together securely. Think of it as the blueprint for how the system is constructed.

### Tech Stack
[^ toc](#table-of-contents)

> **Summary**
>
> This table lists the specific tools and frameworks chosen to build the system. Everything selected is open-source, meaning no licensing costs. The choices cover the web interface for office staff, the WhatsApp connection for field workers, the central server that runs all the business logic, and the database where everything is stored.

All open-source:

| Layer | Technology | Purpose |
|-------|-----------|---------|
| Frontend (Web) | Blazor WebAssembly + MudBlazor | Responsive SPA for white collar users (20%) |
| Frontend (WhatsApp) | WhatsApp Business Cloud API | Conversational interface for blue collar users (80%) |
| Conversation Engine | PMS.WhatsApp (C# library) | Maps PMS actions to WhatsApp interactive messages |
| Backend | ASP.NET Core Web API | Single API serving both channels |
| ORM | Entity Framework Core + Npgsql | Type-safe PostgreSQL access |
| Database | PostgreSQL | Primary data store |
| Auth (Web) | ASP.NET Identity + OpenIddict | SSO (SAML/OAuth) with email/password fallback |
| Auth (WhatsApp) | Phone number verification | Linked to Sage employee record |
| Background Jobs | Hangfire + PostgreSQL storage | Scheduled, recurring, and fire-and-forget background tasks |
| State Management | Stateless (NuGet) | State machines for all entity workflows |
| Integration | ISyncDataProvider (Excel MVP, Sage future) | Sync employees and departments |

### Architectural Rule: All Clients Through OpenAPI
[^ toc](#table-of-contents)

> **Summary**
>
> This rule means every way of accessing the system -- the web app, WhatsApp, AI tools, and any future additions -- must enter through a single front door. This guarantees that security checks, permissions, and activity logging are applied consistently no matter how someone connects. No shortcuts or back doors are allowed.

**All clients -- Blazor, WhatsApp, MCP, and any future integrations -- must communicate with the system exclusively through the OpenAPI layer.** No client may bypass the API to call the Application layer directly. This ensures:

- Single entry point for validation, authentication, authorization, and rate limiting
- One contract (the OpenAPI spec) governs all access
- Audit logging and middleware apply uniformly regardless of channel
- Any new client only needs the OpenAPI spec to integrate

This is a non-negotiable constraint. If a new channel or tool is added, it calls the API over HTTP.

### Clean Architecture
[^ toc](#table-of-contents)

> **Summary**
>
> This shows how the system's code is organised into separate projects, each with a clear responsibility. Think of it as departments within the software: one handles the core business rules, another manages database storage, another runs the WhatsApp channel, and so on. This separation keeps the system maintainable and allows different parts to be updated independently.

```
PMS.sln
|---- src/
|   |---- PMS.Domain/           -- Entities, enums, value objects, state machine configs
|   |---- PMS.Application/      -- Use cases, DTOs, interfaces, validators, job interfaces
|   |---- PMS.Infrastructure/   -- EF Core, sync providers (Excel/Sage), email service, Hangfire job implementations
|   |---- PMS.WhatsApp/         -- Conversation engine, flow definitions, WhatsApp API client
|   |---- PMS.API/              -- ASP.NET Core Web API + WhatsApp webhook endpoints + Hangfire server & dashboard
|   |---- PMS.Web/              -- Blazor WASM frontend
|   `---- PMS.McpServer/        -- MCP server (calls API over HTTP)
|---- tests/
|   |---- PMS.UnitTests/
|   `---- PMS.IntegrationTests/
```

### System Flow
[^ toc](#table-of-contents)

> **Summary**
>
> The diagram below shows how users connect to the system. Office staff use the web app, field workers use WhatsApp, and AI assistants connect through a separate channel. All three routes lead to the same central server, which handles all the business logic and stores data in a single database. This means every employee gets the same experience regardless of how they connect.

```mermaid
graph TD
    subgraph Clients
        BW["🖥️ Blazor WASM<br/><i>White collar (20%)</i>"]
        WA["📱 WhatsApp Business<br/><i>Blue collar (80%)</i>"]
        AI["🤖 AI Tools<br/><i>Claude, agents via MCP</i>"]
    end

    subgraph API["ASP.NET Core Web API"]
        OAL["OpenAPI Layer<br/><i>Swagger / Swashbuckle<br/>Versioned: /api/v1/*</i>"]
        CTR["Controllers"]
        CE["Conversation Engine"]
        HF["⏰ Hangfire<br/><i>Background Jobs</i>"]
        APP["Application Layer<br/><i>Use Cases</i>"]
        OAL --> CTR
        OAL --> CE
        CTR --> APP
        CE --> APP
        HF --> APP
    end

    MCP["MCP Server<br/><i>Model Context Protocol<br/>Tools + Resources</i>"]

    subgraph Data
        PG[("PostgreSQL")]
        SAGE["Sage API"]
    end

    BW -->|"HTTPS (OpenAPI contract)"| OAL
    WA -->|"Webhooks (OpenAPI contract)"| OAL
    AI -->|"MCP (stdio / SSE)"| MCP
    MCP -->|"HTTPS (OpenAPI contract)"| OAL
    APP -->|EF Core| PG
    APP -->|Sync| SAGE
```

All client communication goes through the OpenAPI layer. The Blazor WASM client is generated from the OpenAPI spec (via NSwag or similar), ensuring the frontend always matches the backend contract. WhatsApp webhook endpoints are also documented in the same spec. AI tools connect via the MCP server, which exposes PMS capabilities as tools and resources.

Both channels call the same Application layer use cases. The Conversation Engine translates between WhatsApp message formats and the API's request/response model.

### Background Job Engine
[^ toc](#table-of-contents)

> **Summary**
>
> Many parts of the system need to do work automatically -- sending reminders before a review deadline, expiring old WhatsApp sessions, syncing employee data overnight, or checking in on improvement plans. Rather than building a custom scheduler for each of these, the system uses a single job engine (Hangfire) that manages all automated tasks. It stores job schedules in the same database, retries failed jobs automatically, and provides a dashboard where HR can see what's running and what failed.

**Hangfire** is the background job engine for all scheduled, recurring, and event-driven tasks. It uses PostgreSQL as its job store (no additional infrastructure), runs inside the API process, and provides a built-in web dashboard for monitoring.

#### Why Hangfire
[^ toc](#table-of-contents)

- **PostgreSQL-backed** -- uses the existing database; no Redis, no message broker, no additional infrastructure
- **Built-in dashboard** -- HR Admin or developers can see scheduled jobs, failures, and retry history at `/hangfire`
- **Reliable execution** -- jobs persist across app restarts; failed jobs retry automatically with configurable backoff
- **Simple API** -- fire-and-forget, delayed, recurring, and continuation jobs with one-line calls
- **Battle-tested** -- widely used in enterprise .NET applications

#### Job Categories
[^ toc](#table-of-contents)

| Category | Schedule | Examples |
|----------|----------|---------|
| **Recurring** | Cron schedule | Sage sync (nightly), notification digest, session expiry sweep, feedback request expiry |
| **Delayed** | Run once at a future time | "Send review reminder 3 days before deadline", "Expire this feedback request in 14 days" |
| **Fire-and-forget** | Run immediately in background | Send WhatsApp notification after review submission, log audit entry for bulk operation |
| **Continuation** | Run after another job completes | After Sage sync completes, check for manager changes and notify HR |

#### Registered Jobs
[^ toc](#table-of-contents)

| Job | Type | Schedule / Trigger | Description |
|-----|------|--------------------|-------------|
| `SageSyncJob` | Recurring | Nightly (configurable) | Runs ISyncDataProvider to sync employees and departments |
| `NotificationDispatchJob` | Recurring | Every 30 seconds | Polls Notification table for pending/scheduled items and delivers via appropriate channel |
| `SessionExpiryJob` | Recurring | Every 5 minutes | Expires WhatsApp ConversationSessions inactive for 30+ minutes |
| `FeedbackRequestExpiryJob` | Recurring | Daily | Expires unanswered FeedbackRequests older than 14 days |
| `ReviewDeadlineReminderJob` | Recurring | Daily at 08:00 | Checks for review deadlines approaching in 3 days or 1 day, creates reminder notifications |
| `GoalDeadlineReminderJob` | Recurring | Daily at 08:00 | Checks for goal deadlines approaching in 7 days, creates reminder notifications |
| `PipCheckInReminderJob` | Recurring | Daily at 08:00 | Checks for PIP check-ins due today, creates reminder notifications |
| `ReviewCycleAutoOpenJob` | Recurring | Daily at 00:05 | Opens review cycles whose scheduled start date has arrived |
| `ReviewCycleAutoCloseJob` | Recurring | Daily at 23:55 | Closes review cycles whose end date has passed |

#### Architecture
[^ toc](#table-of-contents)

Jobs are defined as classes in the Application layer (they contain business logic) and registered in Infrastructure (Hangfire configuration). The API project hosts the Hangfire server and dashboard.

```
PMS.Application/Jobs/
|---- ISageSyncJob.cs                    -- Interface
|---- INotificationDispatchJob.cs
|---- ISessionExpiryJob.cs
|---- IFeedbackRequestExpiryJob.cs
|---- IReviewDeadlineReminderJob.cs
|---- IGoalDeadlineReminderJob.cs
|---- IPipCheckInReminderJob.cs
|---- IReviewCycleLifecycleJob.cs

PMS.Infrastructure/Jobs/
|---- SageSyncJob.cs                     -- Implementation
|---- NotificationDispatchJob.cs
|---- SessionExpiryJob.cs
|---- FeedbackRequestExpiryJob.cs
|---- ReviewDeadlineReminderJob.cs
|---- GoalDeadlineReminderJob.cs
|---- PipCheckInReminderJob.cs
|---- ReviewCycleLifecycleJob.cs
|---- HangfireRegistration.cs            -- Registers all recurring jobs on startup
```

#### Dashboard Access
[^ toc](#table-of-contents)

The Hangfire dashboard is mounted at `/hangfire` on the API, protected by role-based authorization (HR Admin only). It shows:

- Active and scheduled jobs with next run times
- Failed jobs with error details and retry buttons
- Job execution history and duration metrics
- Real-time processing status

#### Phased Introduction
[^ toc](#table-of-contents)

Jobs are registered incrementally as their parent modules are delivered:

| Phase | Jobs Added |
|-------|-----------|
| 1 -- Foundation + Goals | `SageSyncJob`, `NotificationDispatchJob`, `GoalDeadlineReminderJob` |
| 2 -- Reviews | `ReviewDeadlineReminderJob`, `ReviewCycleAutoOpenJob`, `ReviewCycleAutoCloseJob` |
| 3 -- Feedback + 360 | `FeedbackRequestExpiryJob` |
| 4 -- Competencies + PIPs | `PipCheckInReminderJob` |
| 5 -- Analytics | (no new jobs -- analytics are on-demand) |

The Hangfire infrastructure (NuGet packages, PostgreSQL storage, dashboard, server registration) is set up once in Phase 1. Subsequent phases only add new job classes.

## Feature Specifications
[^ toc](#table-of-contents)

Detailed feature designs are maintained as separate specification documents linked below. Each feature spec contains full architecture, data flow, interactions, and implementation details.

| Feature | Spec Document | Summary | Phase |
|---------|--------------|---------|-------|
| Organogram | [Organogram Design Spec](2026-03-21-organogram-design.md) | Interactive org chart with combined department/employee hierarchy view, semantic zoom, d3-org-chart via JS interop, role-based access, context menus, search, and HR Admin drag-and-drop management | Phase 1+ |
| CRUD Entity Form Standard | [Spec](2026-03-22-crud-entity-form-standard.md) | Standardised patterns for entity CRUD forms: relationship editing (EntitySelector, InlineChildEditor, RelatedCollection), compact form styling, and all form-related conventions | All Phases |

## Data Model
[^ toc](#table-of-contents)

> **Summary**
>
> This section defines all the information the system stores and how it connects together. It covers employees, departments, goals, reviews, feedback, competencies, improvement plans, and WhatsApp conversations. Every record in the system is described here -- what fields it contains, what it links to, and why it matters for HR operations.

All state transitions use the Stateless library. Each entity with a `Status` field has a corresponding state machine configuration in the Domain layer.

### Entity Relationship Diagram
[^ toc](#table-of-contents)

> **Summary**
>
> The master diagram below shows all entities grouped by color-coded module. Each module has a distinct color -- see the legend at the bottom. Each module section later in this document includes a focused diagram with full field details.

<div align="center">

<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1100 720" width="1100" height="720" style="max-width:100%;font-family:'Segoe UI',system-ui,-apple-system,sans-serif;">
  <!-- Background -->
  <rect width="1100" height="720" rx="8" fill="#0d1117"/>

  <!-- ============================================================ -->
  <!-- MODULE GROUP BOXES                                           -->
  <!-- ============================================================ -->

  <!-- Foundation (Blue) -- center-left -->
  <rect x="30" y="160" width="280" height="310" rx="12" fill="#3b82f610" stroke="#3b82f6" stroke-width="1.5" stroke-dasharray="6,3"/>
  <text x="170" y="185" text-anchor="middle" fill="#3b82f6" font-size="12" font-weight="600">Foundation</text>

  <!-- Goals & OKRs (Green) -- right of Foundation -->
  <rect x="370" y="290" width="200" height="180" rx="12" fill="#10b98110" stroke="#10b981" stroke-width="1.5" stroke-dasharray="6,3"/>
  <text x="470" y="315" text-anchor="middle" fill="#10b981" font-size="12" font-weight="600">Goals &amp; OKRs</text>

  <!-- Performance Reviews (Purple) -- above-right -->
  <rect x="370" y="30" width="370" height="240" rx="12" fill="#a855f710" stroke="#a855f7" stroke-width="1.5" stroke-dasharray="6,3"/>
  <text x="555" y="55" text-anchor="middle" fill="#a855f7" font-size="12" font-weight="600">Performance Reviews</text>

  <!-- Continuous Feedback (Teal) -- below Reviews -->
  <rect x="620" y="290" width="200" height="140" rx="12" fill="#14b8a610" stroke="#14b8a6" stroke-width="1.5" stroke-dasharray="6,3"/>
  <text x="720" y="315" text-anchor="middle" fill="#14b8a6" font-size="12" font-weight="600">Continuous Feedback</text>

  <!-- Competencies & PIPs (Amber) -- far right -->
  <rect x="860" y="30" width="220" height="420" rx="12" fill="#f59e0b10" stroke="#f59e0b" stroke-width="1.5" stroke-dasharray="6,3"/>
  <text x="970" y="55" text-anchor="middle" fill="#f59e0b" font-size="12" font-weight="600">Competencies &amp; PIPs</text>

  <!-- WhatsApp (Orange) -- below Foundation -->
  <rect x="30" y="500" width="280" height="130" rx="12" fill="#f9731610" stroke="#f97316" stroke-width="1.5" stroke-dasharray="6,3"/>
  <text x="170" y="525" text-anchor="middle" fill="#f97316" font-size="12" font-weight="600">WhatsApp</text>

  <!-- Notifications (Red) -- below Goals -->
  <rect x="370" y="500" width="200" height="100" rx="12" fill="#ef444410" stroke="#ef4444" stroke-width="1.5" stroke-dasharray="6,3"/>
  <text x="470" y="525" text-anchor="middle" fill="#ef4444" font-size="12" font-weight="600">Notifications</text>

  <!-- ============================================================ -->
  <!-- ENTITY BOXES                                                 -->
  <!-- ============================================================ -->

  <!-- Foundation entities -->
  <rect x="85" y="200" width="130" height="32" rx="6" fill="#161b22" stroke="#3b82f6" stroke-width="1.2"/>
  <text x="150" y="221" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="600">Employee</text>

  <rect x="85" y="250" width="130" height="32" rx="6" fill="#161b22" stroke="#3b82f6" stroke-width="1.2"/>
  <text x="150" y="271" text-anchor="middle" fill="#e6edf3" font-size="13">Department</text>

  <rect x="85" y="300" width="130" height="32" rx="6" fill="#161b22" stroke="#3b82f6" stroke-width="1.2"/>
  <text x="150" y="321" text-anchor="middle" fill="#e6edf3" font-size="13">SageSync</text>

  <rect x="85" y="350" width="130" height="32" rx="6" fill="#161b22" stroke="#3b82f6" stroke-width="1.2"/>
  <text x="150" y="371" text-anchor="middle" fill="#e6edf3" font-size="13">AuditLog</text>

  <rect x="85" y="400" width="130" height="32" rx="6" fill="#161b22" stroke="#3b82f6" stroke-width="1.2"/>
  <text x="150" y="421" text-anchor="middle" fill="#e6edf3" font-size="13">JobTitle</text>

  <!-- Goals & OKRs entities -->
  <rect x="405" y="335" width="130" height="32" rx="6" fill="#161b22" stroke="#10b981" stroke-width="1.2"/>
  <text x="470" y="356" text-anchor="middle" fill="#e6edf3" font-size="13">Goal</text>

  <rect x="405" y="385" width="130" height="32" rx="6" fill="#161b22" stroke="#10b981" stroke-width="1.2"/>
  <text x="470" y="406" text-anchor="middle" fill="#e6edf3" font-size="13">KeyResult</text>

  <!-- Performance Reviews entities -->
  <rect x="390" y="70" width="130" height="32" rx="6" fill="#161b22" stroke="#a855f7" stroke-width="1.2"/>
  <text x="455" y="91" text-anchor="middle" fill="#e6edf3" font-size="13">ReviewCycle</text>

  <rect x="390" y="120" width="130" height="32" rx="6" fill="#161b22" stroke="#a855f7" stroke-width="1.2"/>
  <text x="455" y="141" text-anchor="middle" fill="#e6edf3" font-size="13">Review</text>

  <rect x="560" y="70" width="150" height="32" rx="6" fill="#161b22" stroke="#a855f7" stroke-width="1.2"/>
  <text x="635" y="91" text-anchor="middle" fill="#e6edf3" font-size="13">ReviewQuestion</text>

  <rect x="560" y="120" width="150" height="32" rx="6" fill="#161b22" stroke="#a855f7" stroke-width="1.2"/>
  <text x="635" y="141" text-anchor="middle" fill="#e6edf3" font-size="13">ReviewResponse</text>

  <rect x="460" y="175" width="150" height="32" rx="6" fill="#161b22" stroke="#a855f7" stroke-width="1.2"/>
  <text x="535" y="196" text-anchor="middle" fill="#e6edf3" font-size="13">PeerNomination</text>

  <!-- Continuous Feedback entities -->
  <rect x="650" y="335" width="140" height="32" rx="6" fill="#161b22" stroke="#14b8a6" stroke-width="1.2"/>
  <text x="720" y="356" text-anchor="middle" fill="#e6edf3" font-size="13">Feedback</text>

  <rect x="640" y="385" width="160" height="32" rx="6" fill="#161b22" stroke="#14b8a6" stroke-width="1.2"/>
  <text x="720" y="406" text-anchor="middle" fill="#e6edf3" font-size="13">FeedbackRequest</text>

  <!-- Competencies & PIPs entities -->
  <rect x="885" y="75" width="170" height="32" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.2"/>
  <text x="970" y="96" text-anchor="middle" fill="#e6edf3" font-size="13">Competency</text>

  <rect x="885" y="125" width="170" height="32" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.2"/>
  <text x="970" y="146" text-anchor="middle" fill="#e6edf3" font-size="13">RoleCompetency</text>

  <rect x="870" y="185" width="200" height="32" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.2"/>
  <text x="970" y="206" text-anchor="middle" fill="#e6edf3" font-size="12">CompetencyAssessment</text>

  <rect x="905" y="260" width="130" height="32" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.2"/>
  <text x="970" y="281" text-anchor="middle" fill="#e6edf3" font-size="13">PIP</text>

  <rect x="905" y="310" width="130" height="32" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.2"/>
  <text x="970" y="331" text-anchor="middle" fill="#e6edf3" font-size="13">PIPGoal</text>

  <rect x="905" y="360" width="130" height="32" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.2"/>
  <text x="970" y="381" text-anchor="middle" fill="#e6edf3" font-size="13">PIPCheckIn</text>

  <!-- WhatsApp entities -->
  <rect x="50" y="545" width="180" height="32" rx="6" fill="#161b22" stroke="#f97316" stroke-width="1.2"/>
  <text x="140" y="566" text-anchor="middle" fill="#e6edf3" font-size="13">ConversationSession</text>

  <rect x="80" y="590" width="130" height="32" rx="6" fill="#161b22" stroke="#f97316" stroke-width="1.2"/>
  <text x="145" y="611" text-anchor="middle" fill="#e6edf3" font-size="13">MessageLog</text>

  <!-- Notifications entity -->
  <rect x="405" y="545" width="130" height="32" rx="6" fill="#161b22" stroke="#ef4444" stroke-width="1.2"/>
  <text x="470" y="566" text-anchor="middle" fill="#e6edf3" font-size="13">Notification</text>

  <!-- ============================================================ -->
  <!-- RELATIONSHIP LINES -- within modules (solid, module color)    -->
  <!-- ============================================================ -->
  <defs>
    <marker id="arrow" viewBox="0 0 10 6" refX="10" refY="3" markerWidth="8" markerHeight="6" orient="auto-start-reverse">
      <path d="M0,0 L10,3 L0,6" fill="none" stroke="#484f58" stroke-width="1"/>
    </marker>
  </defs>

  <!-- Foundation: Employee <-> Department -->
  <line x1="150" y1="232" x2="150" y2="250" stroke="#3b82f680" stroke-width="1"/>
  <text x="165" y="245" fill="#3b82f6" font-size="9">1:N</text>

  <!-- Foundation: Employee self-ref (reports to) -->
  <path d="M215,210 Q240,210 240,230 Q240,216 215,216" fill="none" stroke="#3b82f680" stroke-width="1"/>
  <text x="245" y="222" fill="#3b82f6" font-size="8">self</text>

  <!-- Foundation: Department self-ref (parent) -->
  <path d="M215,260 Q240,260 240,280 Q240,266 215,266" fill="none" stroke="#3b82f680" stroke-width="1"/>
  <text x="245" y="272" fill="#3b82f6" font-size="8">self</text>

  <!-- Foundation: Employee -> SageSync -->
  <line x1="150" y1="282" x2="150" y2="300" stroke="#3b82f680" stroke-width="1"/>

  <!-- Foundation: Employee -> AuditLog -->
  <line x1="150" y1="332" x2="150" y2="350" stroke="#3b82f680" stroke-width="1"/>
  <text x="165" y="345" fill="#3b82f6" font-size="9">1:N</text>

  <!-- Foundation: Employee -> JobTitle -->
  <line x1="150" y1="382" x2="150" y2="400" stroke="#3b82f680" stroke-width="1"/>
  <text x="165" y="395" fill="#3b82f6" font-size="9">N:1</text>

  <!-- Goals: Goal <-> KeyResult -->
  <line x1="470" y1="367" x2="470" y2="385" stroke="#10b98180" stroke-width="1"/>
  <text x="485" y="380" fill="#10b981" font-size="9">1:N</text>

  <!-- Goals: Goal self-ref -->
  <path d="M535,345 Q555,345 555,365 Q555,351 535,351" fill="none" stroke="#10b98180" stroke-width="1"/>
  <text x="560" y="357" fill="#10b981" font-size="8">self</text>

  <!-- Reviews: ReviewCycle -> Review -->
  <line x1="455" y1="102" x2="455" y2="120" stroke="#a855f780" stroke-width="1"/>
  <text x="462" y="115" fill="#a855f7" font-size="9">1:N</text>

  <!-- Reviews: ReviewCycle -> ReviewQuestion -->
  <line x1="520" y1="86" x2="560" y2="86" stroke="#a855f780" stroke-width="1"/>
  <text x="535" y="82" fill="#a855f7" font-size="9">1:N</text>

  <!-- Reviews: Review -> ReviewResponse -->
  <line x1="520" y1="136" x2="560" y2="136" stroke="#a855f780" stroke-width="1"/>
  <text x="535" y="132" fill="#a855f7" font-size="9">1:N</text>

  <!-- Reviews: ReviewQuestion -> ReviewResponse -->
  <line x1="635" y1="102" x2="635" y2="120" stroke="#a855f780" stroke-width="1"/>
  <text x="645" y="115" fill="#a855f7" font-size="9">1:N</text>

  <!-- Reviews: ReviewCycle -> PeerNomination -->
  <line x1="455" y1="152" x2="490" y2="175" stroke="#a855f780" stroke-width="1"/>
  <text x="458" y="168" fill="#a855f7" font-size="9">1:N</text>

  <!-- Feedback: Feedback <-> FeedbackRequest -->
  <line x1="720" y1="367" x2="720" y2="385" stroke="#14b8a680" stroke-width="1"/>
  <text x="735" y="380" fill="#14b8a6" font-size="9">N:1</text>

  <!-- Competencies: Competency -> RoleCompetency -->
  <line x1="970" y1="107" x2="970" y2="125" stroke="#f59e0b80" stroke-width="1"/>
  <text x="985" y="120" fill="#f59e0b" font-size="9">1:N</text>

  <!-- Competencies: RoleCompetency -> CompetencyAssessment (indirect via Competency) -->
  <line x1="970" y1="157" x2="970" y2="185" stroke="#f59e0b80" stroke-width="1"/>

  <!-- Competencies: PIP -> PIPGoal -->
  <line x1="970" y1="292" x2="970" y2="310" stroke="#f59e0b80" stroke-width="1"/>
  <text x="985" y="305" fill="#f59e0b" font-size="9">1:N</text>

  <!-- Competencies: PIP -> PIPCheckIn -->
  <line x1="970" y1="342" x2="970" y2="360" stroke="#f59e0b80" stroke-width="1"/>
  <text x="985" y="355" fill="#f59e0b" font-size="9">1:N</text>

  <!-- WhatsApp: ConversationSession -> MessageLog -->
  <line x1="140" y1="577" x2="145" y2="590" stroke="#f9731680" stroke-width="1"/>
  <text x="155" y="587" fill="#f97316" font-size="9">1:N</text>

  <!-- ============================================================ -->
  <!-- RELATIONSHIP LINES -- cross-module (dashed gray)              -->
  <!-- ============================================================ -->

  <!-- Employee -> Goal -->
  <line x1="215" y1="216" x2="405" y2="345" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="300" y="270" fill="#484f58" font-size="9">1:N</text>

  <!-- Employee -> Review (subject/reviewer) -->
  <line x1="215" y1="210" x2="390" y2="136" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="290" y="165" fill="#484f58" font-size="9">1:N</text>

  <!-- Employee -> PeerNomination -->
  <line x1="215" y1="206" x2="460" y2="191" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>

  <!-- Employee -> Feedback -->
  <line x1="215" y1="220" x2="650" y2="348" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="420" y="282" fill="#484f58" font-size="9">1:N</text>

  <!-- Employee -> FeedbackRequest -->
  <line x1="215" y1="224" x2="640" y2="398" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>

  <!-- Employee -> CompetencyAssessment -->
  <line x1="215" y1="212" x2="870" y2="200" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="540" y="200" fill="#484f58" font-size="9">1:N</text>

  <!-- Employee -> PIP -->
  <line x1="215" y1="218" x2="905" y2="274" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="560" y="240" fill="#484f58" font-size="9">1:N</text>

  <!-- Employee -> ConversationSession -->
  <line x1="150" y1="432" x2="140" y2="545" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="155" y="490" fill="#484f58" font-size="9">1:N</text>

  <!-- Employee -> Notification -->
  <line x1="215" y1="226" x2="405" y2="558" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="295" y="400" fill="#484f58" font-size="9">1:N</text>

  <!-- JobTitle -> RoleCompetency -->
  <line x1="215" y1="416" x2="885" y2="141" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="550" y="270" fill="#484f58" font-size="9">1:N</text>

  <!-- Review -> CompetencyAssessment (during review) -->
  <line x1="520" y1="130" x2="870" y2="198" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>

  <!-- Department -> Employee (headed by) -->
  <!-- already shown via Foundation internal line -->

  <!-- ============================================================ -->
  <!-- LEGEND                                                       -->
  <!-- ============================================================ -->
  <rect x="30" y="660" width="1040" height="40" rx="6" fill="#161b22"/>

  <!-- Foundation -->
  <rect x="50" y="672" width="12" height="12" rx="2" fill="#3b82f6"/>
  <text x="67" y="683" fill="#e6edf3" font-size="11">Foundation</text>

  <!-- Goals -->
  <rect x="165" y="672" width="12" height="12" rx="2" fill="#10b981"/>
  <text x="182" y="683" fill="#e6edf3" font-size="11">Goals &amp; OKRs</text>

  <!-- Reviews -->
  <rect x="305" y="672" width="12" height="12" rx="2" fill="#a855f7"/>
  <text x="322" y="683" fill="#e6edf3" font-size="11">Reviews</text>

  <!-- Feedback -->
  <rect x="405" y="672" width="12" height="12" rx="2" fill="#14b8a6"/>
  <text x="422" y="683" fill="#e6edf3" font-size="11">Feedback</text>

  <!-- Competencies -->
  <rect x="525" y="672" width="12" height="12" rx="2" fill="#f59e0b"/>
  <text x="542" y="683" fill="#e6edf3" font-size="11">Competencies &amp; PIPs</text>

  <!-- WhatsApp -->
  <rect x="705" y="672" width="12" height="12" rx="2" fill="#f97316"/>
  <text x="722" y="683" fill="#e6edf3" font-size="11">WhatsApp</text>

  <!-- Notifications -->
  <rect x="820" y="672" width="12" height="12" rx="2" fill="#ef4444"/>
  <text x="837" y="683" fill="#e6edf3" font-size="11">Notifications</text>

  <!-- Legend labels -->
  <text x="940" y="683" fill="#484f58" font-size="10">-- within module</text>
  <line x="940" y1="678" x2="955" y2="678" stroke="#484f58" stroke-width="1" stroke-dasharray="3,2"/>
  <text x="960" y="683" fill="#484f58" font-size="10">--- cross-module</text>
</svg>

</div>

> For an interactive version with field details, filtering, and click-to-inspect, open the [ERD Playground](../../pms-erd.html).

> **Convention:** In the per-section diagrams below, stub entities (shown without fields) represent references to entities defined in other modules. Full field details appear only in the entity's home section.

### Foundation Entities
[^ toc](#table-of-contents)

> **Summary**
>
> These are the core people and organisation records: employees, departments, sync history from Sage, and the audit trail that tracks every change. This is the foundation that all other modules -- goals, reviews, feedback -- are built upon.

All entities inherit `CreatedAt`, `UpdatedAt`, `IsDeleted` (bool), and `DeletedAt` (DateTime, nullable) from a `BaseEntity` class. Soft-delete is used across all entities -- hard deletes are not performed. EF Core global query filters exclude soft-deleted records by default.

<div style="max-width:100%;overflow-x:auto">
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1000 680" width="1000" height="680" style="max-width:100%;font-family:'Segoe UI',system-ui,-apple-system,sans-serif;">
  <rect width="1000" height="680" rx="8" fill="#0d1117"/>

  <!-- Employee (18 fields -> 18x20 + 35 = 395h) -->
  <rect x="30" y="30" width="280" height="395" rx="6" fill="#161b22" stroke="#3b82f6" stroke-width="1.5"/>
  <rect x="30" y="30" width="280" height="28" rx="6" fill="#3b82f620"/>
  <text x="170" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">Employee</text>
  <text x="40" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="40" y="94" fill="#e6edf3" font-family="monospace" font-size="10.5">string SageEmployeeId "nullable"</text>
  <text x="40" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">string Email</text>
  <text x="40" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">string FirstName</text>
  <text x="40" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">string LastName</text>
  <text x="40" y="174" fill="#e6edf3" font-family="monospace" font-size="10.5">string Title "nullable"</text>
  <text x="40" y="194" fill="#e6edf3" font-family="monospace" font-size="10.5">string JobLevel "nullable"</text>
  <text x="40" y="214" fill="#f0883e" font-family="monospace" font-size="10.5">Guid ManagerId FK "nullable, self-ref"</text>
  <text x="40" y="234" fill="#f0883e" font-family="monospace" font-size="10.5">Guid DepartmentId FK "nullable"</text>
  <text x="40" y="254" fill="#e6edf3" font-family="monospace" font-size="10.5">FlagsEnum Role</text>
  <text x="40" y="274" fill="#e6edf3" font-family="monospace" font-size="10.5">string PhoneNumber "nullable"</text>
  <text x="40" y="294" fill="#e6edf3" font-family="monospace" font-size="10.5">string PinHash "nullable"</text>
  <text x="40" y="314" fill="#e6edf3" font-family="monospace" font-size="10.5">int PinFailedAttempts "default 0"</text>
  <text x="40" y="334" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime PinLockedUntil "nullable"</text>
  <text x="40" y="354" fill="#e6edf3" font-family="monospace" font-size="10.5">PreferredChannel PreferredChannel</text>
  <text x="40" y="374" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime HireDate "nullable"</text>
  <text x="40" y="394" fill="#e6edf3" font-family="monospace" font-size="10.5">EmployeeStatus Status</text>

  <!-- Department (5 fields -> 5x20 + 35 = 135h) -->
  <rect x="380" y="30" width="280" height="135" rx="6" fill="#161b22" stroke="#3b82f6" stroke-width="1.5"/>
  <rect x="380" y="30" width="280" height="28" rx="6" fill="#3b82f620"/>
  <text x="520" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">Department</text>
  <text x="390" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="390" y="94" fill="#e6edf3" font-family="monospace" font-size="10.5">string Name</text>
  <text x="390" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">string SageDepartmentId "nullable"</text>
  <text x="390" y="134" fill="#f0883e" font-family="monospace" font-size="10.5">Guid ParentDepartmentId FK "nullable"</text>
  <text x="390" y="154" fill="#f0883e" font-family="monospace" font-size="10.5">Guid HeadId FK "nullable"</text>

  <!-- SageSync (12 fields -> 12x20 + 35 = 275h) -->
  <rect x="380" y="200" width="280" height="275" rx="6" fill="#161b22" stroke="#3b82f6" stroke-width="1.5"/>
  <rect x="380" y="200" width="280" height="28" rx="6" fill="#3b82f620"/>
  <text x="520" y="219" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">SageSync</text>
  <text x="390" y="244" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="390" y="264" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime SyncedAt</text>
  <text x="390" y="284" fill="#e6edf3" font-family="monospace" font-size="10.5">string Status</text>
  <text x="390" y="304" fill="#e6edf3" font-family="monospace" font-size="10.5">int EmployeesProcessed</text>
  <text x="390" y="324" fill="#e6edf3" font-family="monospace" font-size="10.5">int DepartmentsProcessed</text>
  <text x="390" y="344" fill="#e6edf3" font-family="monospace" font-size="10.5">int EmployeesCreated</text>
  <text x="390" y="364" fill="#e6edf3" font-family="monospace" font-size="10.5">int EmployeesUpdated</text>
  <text x="390" y="384" fill="#e6edf3" font-family="monospace" font-size="10.5">int EmployeesDeactivated</text>
  <text x="390" y="404" fill="#e6edf3" font-family="monospace" font-size="10.5">int DepartmentsCreated</text>
  <text x="390" y="424" fill="#e6edf3" font-family="monospace" font-size="10.5">int DepartmentsUpdated</text>
  <text x="390" y="444" fill="#e6edf3" font-family="monospace" font-size="10.5">string Errors "JSON, nullable"</text>
  <text x="390" y="464" fill="#f0883e" font-family="monospace" font-size="10.5">Guid TriggeredById FK "nullable"</text>

  <!-- AuditLog (9 fields -> 9x20 + 35 = 215h) -->
  <rect x="720" y="30" width="260" height="215" rx="6" fill="#161b22" stroke="#3b82f6" stroke-width="1.5"/>
  <rect x="720" y="30" width="260" height="28" rx="6" fill="#3b82f620"/>
  <text x="850" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">AuditLog</text>
  <text x="730" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="730" y="94" fill="#e6edf3" font-family="monospace" font-size="10.5">AuditAction Action</text>
  <text x="730" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">string EntityType</text>
  <text x="730" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">Guid EntityId</text>
  <text x="730" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">Channel Channel</text>
  <text x="730" y="174" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime Timestamp</text>
  <text x="730" y="194" fill="#f0883e" font-family="monospace" font-size="10.5">Guid ChangedById FK "nullable"</text>
  <text x="730" y="214" fill="#e6edf3" font-family="monospace" font-size="10.5">string OldValues "JSON, nullable"</text>
  <text x="730" y="234" fill="#e6edf3" font-family="monospace" font-size="10.5">string NewValues "JSON, nullable"</text>

  <!-- Relationship lines -->
  <!-- Employee.DepartmentId -> Department.Id (belongs to, N:1) -->
  <path d="M310,234 Q345,234 345,74 Q345,74 380,74" fill="none" stroke="#3b82f680" stroke-width="1.2"/>
  <text x="348" y="154" fill="#3b82f6" font-size="9">N:1</text>

  <!-- Employee self-ref ManagerId (reports to) -->
  <path d="M30,214 Q10,214 10,74 Q10,74 30,74" fill="none" stroke="#3b82f680" stroke-width="1.2"/>
  <text x="2" y="148" fill="#3b82f6" font-size="8">self</text>

  <!-- Department self-ref ParentDepartmentId (parent) -->
  <path d="M660,134 Q680,134 680,74 Q680,74 660,74" fill="none" stroke="#3b82f680" stroke-width="1.2"/>
  <text x="684" y="104" fill="#3b82f6" font-size="8">self</text>

  <!-- Department.HeadId -> Employee.Id (headed by, N:1) -->
  <line x1="380" y1="154" x2="310" y2="74" stroke="#3b82f680" stroke-width="1.2"/>
  <text x="338" y="108" fill="#3b82f6" font-size="9">N:1</text>

  <!-- SageSync.TriggeredById -> Employee.Id (triggered by, N:1) -->
  <path d="M380,464 Q346,464 346,74 Q346,74 310,74" fill="none" stroke="#3b82f680" stroke-width="1.2"/>
  <text x="332" y="270" fill="#3b82f6" font-size="9">N:1</text>

  <!-- AuditLog.ChangedById -> Employee.Id (changed by, N:1) -->
  <line x1="720" y1="194" x2="310" y2="74" stroke="#3b82f680" stroke-width="1.2"/>
  <text x="510" y="126" fill="#3b82f6" font-size="9">N:1</text>

  <!-- Legend -->
  <rect x="30" y="640" width="940" height="28" rx="6" fill="#161b22"/>
  <rect x="50" y="648" width="12" height="12" rx="2" fill="#3b82f6"/>
  <text x="67" y="659" fill="#e6edf3" font-size="10">Foundation entities</text>
  <text x="200" y="659" fill="#3fb950" font-size="10">■ PK</text>
  <text x="250" y="659" fill="#f0883e" font-size="10">■ FK</text>
  <text x="300" y="659" fill="#e6edf3" font-size="10">■ Regular field</text>
</svg>
</div>

#### Employee
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Active | Inactive | Business Rules |
|-----------|------|----------|---------|--------|----------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only | Read-only | |
| SageEmployeeId | string | Yes | -- | Read-only | Read-only | Synced from Sage, maps to Sage record |
| Email | string | Yes | -- | Read-only | Read-only | Synced from Sage |
| FirstName | string | Yes | -- | Read-only | Read-only | Synced from Sage |
| LastName | string | Yes | -- | Read-only | Read-only | Synced from Sage |
| Title | string | No | -- | Read-only | Read-only | Synced from Sage, mapped to [JobTitle](#competency-frameworks) during sync |
| JobLevel | string | No | -- | Read-only | Read-only | Synced from Sage |
| ManagerId | FK -> Employee | No | -- | Read-only | Read-only | Synced from Sage, self-referencing |
| DepartmentId | FK -> [Department](#department) | Yes | -- | Read-only | Read-only | Synced from Sage |
| JobTitleId | FK -> [JobTitle](#competency-frameworks) | No | null | Editable | Read-only | Mapped from Title during sync, links to competency framework |
| Role | [Employee, Manager, DepartmentHead, HRAdmin, Executive] | Yes | Employee | Editable | Read-only | Flags enum -- supports multiple roles |
| PhoneNumber | string | No | -- | Editable | Read-only | Used for WhatsApp channel identification |
| PinHash | string | No | null | Editable | Read-only | Hashed 4-digit PIN for WhatsApp auth. Never stored in plain text |
| PinFailedAttempts | int | Yes | 0 | Editable | Read-only | Tracks consecutive failed PIN attempts |
| PinLockedUntil | DateTime | No | null | Editable | Read-only | Set to 15 minutes from lockout when max attempts (3) reached |
| PreferredChannel | [Web, WhatsApp] | Yes | Web | Editable | Read-only | |
| HireDate | DateTime | No | -- | Read-only | Read-only | Synced from Sage |
| Status | [Active, Inactive] | Yes | Active | Editable | Editable | Synced from Sage |

> **Sage-sourced fields** (Email, FirstName, LastName, Title, JobLevel, ManagerId, DepartmentId, HireDate, Status) are read-only in the PMS -- they are overwritten on each sync.

#### Department
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| SageDepartmentId | string | Yes | -- | Synced from Sage, maps to Sage record |
| Name | string | Yes | -- | Synced from Sage |
| ParentDepartmentId | FK -> Department | No | null | **Deferred** -- see [Department Hierarchy Navigation](#department-hierarchy-navigation). Field synced from Sage but no tree UI in MVP. |
| HeadId | FK -> [Employee](#employee) | No | null | |

> Department records are synced from Sage. Fields are read-only in the PMS.

#### SageSync
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| SyncedAt | DateTime | Yes | Now | |
| Status | [Pending, Completed, Failed] | Yes | Pending | String field, not enum |
| EmployeesProcessed | int | Yes | 0 | |
| DepartmentsProcessed | int | Yes | 0 | |
| EmployeesCreated | int | Yes | 0 | |
| EmployeesUpdated | int | Yes | 0 | |
| EmployeesDeactivated | int | Yes | 0 | |
| DepartmentsCreated | int | Yes | 0 | |
| DepartmentsUpdated | int | Yes | 0 | |
| Errors | JSON | No | null | Structured error log for failed records |
| TriggeredById | FK -> [Employee](#employee) | No | null | Employee who triggered manual sync |

> Sage is the source of truth. Employee and Department records are synced on a schedule or on-demand via the `SageSyncJob` Hangfire recurring job (see [Background Job Engine](#background-job-engine)).

#### AuditLog
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| EntityType | string | Yes | -- | e.g. "Review", "PIP", "Goal" |
| EntityId | Guid | Yes | -- | |
| Action | [Created, Updated, Deleted, StateChanged] | Yes | -- | |
| ChangedById | FK -> [Employee](#employee) | No | null | nullable -- system-initiated changes may not have a user |
| Channel | [Web, WhatsApp, MCP, System] | Yes | -- | Tracks which channel initiated the change |
| OldValues | JSON | No | null | Previous state of changed fields |
| NewValues | JSON | No | null | New state of changed fields |
| Timestamp | DateTime | Yes | Now | |

> Implemented via EF Core SaveChanges interceptor. Automatically captures all changes to Reviews, PIPs, CompetencyAssessments, Goals, and Feedback. Critical for compliance -- PIP data may surface in labor disputes. AuditLog records are immutable -- never updated or deleted.

### Goals & OKRs
[^ toc](#table-of-contents)

> **Summary**
>
> Goals are the objectives each employee works toward -- for example, "Increase production output by 15%." Each goal has measurable key results that define what success looks like in concrete numbers. Goals can cascade from organisation-wide targets down to team and individual levels, so everyone's work connects to the bigger picture.

<div style="max-width:100%;overflow-x:auto">
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1000 380" width="1000" height="380" style="max-width:100%;font-family:'Segoe UI',system-ui,-apple-system,sans-serif;">
  <rect width="1000" height="380" rx="8" fill="#0d1117"/>

  <!-- Goal (12 fields -> 12x20 + 35 = 275h) -->
  <rect x="30" y="30" width="320" height="275" rx="6" fill="#161b22" stroke="#10b981" stroke-width="1.5"/>
  <rect x="30" y="30" width="320" height="28" rx="6" fill="#10b98120"/>
  <text x="190" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">Goal</text>
  <text x="40" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="40" y="94" fill="#e6edf3" font-family="monospace" font-size="10.5">string Title</text>
  <text x="40" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">string Description "nullable"</text>
  <text x="40" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">GoalStatus Status</text>
  <text x="40" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">GoalType Type</text>
  <text x="40" y="174" fill="#e6edf3" font-family="monospace" font-size="10.5">int Weight "0-100, default 100"</text>
  <text x="40" y="194" fill="#e6edf3" font-family="monospace" font-size="10.5">int ManualProgress "0-100"</text>
  <text x="40" y="214" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime DueDate "nullable"</text>
  <text x="40" y="234" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime PeriodStart "nullable, deferred"</text>
  <text x="40" y="254" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime PeriodEnd "nullable, deferred"</text>
  <text x="40" y="274" fill="#f0883e" font-family="monospace" font-size="10.5">Guid EmployeeId FK</text>
  <text x="40" y="294" fill="#f0883e" font-family="monospace" font-size="10.5">Guid ParentGoalId FK "nullable, deferred"</text>

  <!-- KeyResult (7 fields -> 7x20 + 35 = 175h) -->
  <rect x="420" y="30" width="330" height="175" rx="6" fill="#161b22" stroke="#10b981" stroke-width="1.5"/>
  <rect x="420" y="30" width="330" height="28" rx="6" fill="#10b98120"/>
  <text x="585" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">KeyResult</text>
  <text x="430" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="430" y="94" fill="#e6edf3" font-family="monospace" font-size="10.5">string Title</text>
  <text x="430" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">KeyResultUnit Unit</text>
  <text x="430" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">KeyResultStatus Status</text>
  <text x="430" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">decimal TargetValue</text>
  <text x="430" y="174" fill="#e6edf3" font-family="monospace" font-size="10.5">decimal CurrentValue</text>
  <text x="430" y="194" fill="#f0883e" font-family="monospace" font-size="10.5">Guid GoalId FK</text>

  <!-- Stub: Employee (gray, dashed) -->
  <rect x="820" y="120" width="130" height="32" rx="6" fill="#161b22" stroke="#6b7280" stroke-width="1.2" stroke-dasharray="5,3"/>
  <text x="885" y="141" text-anchor="middle" fill="#8b949e" font-size="12" font-style="italic">Employee</text>

  <!-- Relationship lines -->
  <!-- Goal.EmployeeId -> Employee stub (N:1) -->
  <line x1="350" y1="274" x2="820" y2="136" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="585" y="198" fill="#484f58" font-size="9">N:1</text>

  <!-- KeyResult.GoalId -> Goal.Id (N:1) -->
  <line x1="420" y1="194" x2="350" y2="74" stroke="#10b98180" stroke-width="1.2"/>
  <text x="378" y="128" fill="#10b981" font-size="9">N:1</text>

  <!-- Goal self-ref ParentGoalId -> Id -->
  <path d="M30,294 Q10,294 10,74 Q10,74 30,74" fill="none" stroke="#10b98180" stroke-width="1.2"/>
  <text x="2" y="184" fill="#10b981" font-size="8">self</text>

  <!-- Legend -->
  <rect x="30" y="340" width="940" height="28" rx="6" fill="#161b22"/>
  <rect x="50" y="348" width="12" height="12" rx="2" fill="#10b981"/>
  <text x="67" y="359" fill="#e6edf3" font-size="10">Goals &amp; OKRs</text>
  <rect x="180" y="348" width="12" height="12" rx="2" fill="none" stroke="#6b7280" stroke-dasharray="3,2"/>
  <text x="197" y="359" fill="#8b949e" font-size="10">Stub (other module)</text>
  <text x="340" y="359" fill="#3fb950" font-size="10">■ PK</text>
  <text x="390" y="359" fill="#f0883e" font-size="10">■ FK</text>
</svg>
</div>

#### Goal
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Draft | Active | Completed | Cancelled | Business Rules |
|-----------|------|----------|---------|-------|--------|-----------|-----------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only | Read-only | Read-only | Read-only | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | Read-only | Set on creation, cannot change |
| Title | string | Yes | -- | Editable | Read-only | Read-only | Read-only | Max 200 characters |
| Description | string | No | -- | Editable | Editable | Read-only | Read-only | |
| Type | [Individual, Team, Organization] | Yes | Individual | Editable | Read-only | Read-only | Read-only | **Deferred** -- Team/Organization types only meaningful with [Goal Cascading](#goal-cascading). MVP: always Individual. |
| ParentGoalId | FK -> Goal | No | null | Editable | Read-only | Read-only | Read-only | **Deferred** -- see [Goal Cascading](#goal-cascading). Field exists in schema but not exposed in UI. |
| PeriodStart | DateTime | No | -- | Editable | Read-only | Read-only | Read-only | **Deferred** -- see [Goal Period Filtering](#goal-period-filtering). Field exists in schema but not exposed in UI. |
| PeriodEnd | DateTime | No | -- | Editable | Read-only | Read-only | Read-only | **Deferred** -- see [Goal Period Filtering](#goal-period-filtering). Field exists in schema but not exposed in UI. |
| Status | [Draft, Active, Completed, Cancelled] | Yes | Draft | Editable | Editable | Editable | Editable | See status transitions below |
| DueDate | DateTime | No | -- | Editable | Editable | Read-only | Read-only | Must be future date on creation |
| Weight | int | Yes | 100 | Editable | Read-only | Read-only | Read-only | 0-100. All of an employee's goals should sum to 100% |
| ManualProgress | int | -- | 0 | Read-only | Editable | Read-only | Read-only | Used when Goal has no Key Results; otherwise CalculatedProgress (computed from Key Results) is shown |
| KeyResults | Collection of [KeyResult](#key-result) | No | -- | Add/Edit/Remove | Add, Edit targets | Read-only | Read-only | Current values editable while Active. 0-5 per goal |

**State Diagram**

```mermaid
stateDiagram-v2
    [*] --> Draft : Create
    Draft --> Active : Activate
    Active --> Completed : Complete
    Active --> Cancelled : Cancel
```

| From | Allowed To | Notes |
|------|-----------|-------|
| Draft | Active, Cancelled | Cannot activate if Title is empty |
| Active | Completed, Cancelled | |
| Completed | Active | Reopen |
| Cancelled | Draft | Reopen for rework |

**Validation Rules**
- All of an employee's goal Weights should sum to 100%
- Cannot transition to Active if Title is empty
- **Progress modes:** When a Goal has one or more Key Results, Progress is calculated automatically as the weighted average of Key Result completion percentages -- the progress field is read-only and not shown as an input. When a Goal has no Key Results, a manual slider is rendered (range 0-100, step 5) allowing the employee to report progress directly.

#### Key Result
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Draft (parent) | Active (parent) | Completed (parent) | Cancelled (parent) | Business Rules |
|-----------|------|----------|---------|----------------|-----------------|--------------------|--------------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only | Read-only | Read-only | Read-only | |
| GoalId | FK -> [Goal](#goal) | Yes | -- | Read-only | Read-only | Read-only | Read-only | Set on creation |
| Title | string | Yes | -- | Editable | Read-only | Read-only | Read-only | |
| TargetValue | decimal | Yes | 100 | Editable | Editable | Read-only | Read-only | For Boolean unit, always 1 |
| CurrentValue | decimal | Yes | 0 | Read-only | Editable | Read-only | Read-only | Updated via progress tracking |
| Unit | [Percentage, Number, Currency, Boolean] | Yes | Percentage | Editable | Read-only | Read-only | Read-only | Determines input type in UI |
| Status | [OnTrack, AtRisk, Behind] | Yes | OnTrack | Read-only | Calculated | Read-only | Read-only | Derived from CurrentValue vs TargetValue and DueDate |

> Each Goal has 0-5 measurable Key Results. Goals can cascade (ParentGoalId) from org-level down to individual. When a Goal has Key Results, Progress is calculated as the weighted average of Key Result completion percentages.

### Performance Reviews
[^ toc](#table-of-contents)

> **Summary**
>
> This covers the full lifecycle of performance reviews. HR creates a review cycle (e.g., "Q1 2026 Review"), configures which perspectives to include (self-assessment, manager review, peer feedback, upward reviews), and the system automatically generates all the individual reviews. Managers nominate peer reviewers, employees complete their assessments, and HR can calibrate ratings across the organisation before finalising results.

<div style="max-width:100%;overflow-x:auto">
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1000 520" width="1000" height="520" style="max-width:100%;font-family:'Segoe UI',system-ui,-apple-system,sans-serif;">
  <rect width="1000" height="520" rx="8" fill="#0d1117"/>

  <!-- ReviewCycle (8 fields -> 8x20 + 35 = 195h) -->
  <rect x="30" y="30" width="310" height="195" rx="6" fill="#161b22" stroke="#a855f7" stroke-width="1.5"/>
  <rect x="30" y="30" width="310" height="28" rx="6" fill="#a855f720"/>
  <text x="185" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">ReviewCycle</text>
  <text x="40" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="40" y="94" fill="#e6edf3" font-family="monospace" font-size="10.5">string Name</text>
  <text x="40" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">CycleTypeEnum Type</text>
  <text x="40" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">JSON Perspectives</text>
  <text x="40" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">JSON DepartmentScope "nullable"</text>
  <text x="40" y="174" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime StartDate</text>
  <text x="40" y="194" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime EndDate</text>
  <text x="40" y="214" fill="#e6edf3" font-family="monospace" font-size="10.5">CycleStatusEnum Status</text>

  <!-- Review (8 fields -> 8x20 + 35 = 195h) -->
  <rect x="30" y="260" width="310" height="195" rx="6" fill="#161b22" stroke="#a855f7" stroke-width="1.5"/>
  <rect x="30" y="260" width="310" height="28" rx="6" fill="#a855f720"/>
  <text x="185" y="279" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">Review</text>
  <text x="40" y="304" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="40" y="324" fill="#f0883e" font-family="monospace" font-size="10.5">Guid CycleId FK</text>
  <text x="40" y="344" fill="#f0883e" font-family="monospace" font-size="10.5">Guid EmployeeId FK "person being reviewed"</text>
  <text x="40" y="364" fill="#f0883e" font-family="monospace" font-size="10.5">Guid ReviewerId FK "person giving review"</text>
  <text x="40" y="384" fill="#e6edf3" font-family="monospace" font-size="10.5">ReviewTypeEnum Type</text>
  <text x="40" y="404" fill="#e6edf3" font-family="monospace" font-size="10.5">ReviewStatusEnum Status</text>
  <text x="40" y="424" fill="#e6edf3" font-family="monospace" font-size="10.5">int OverallRating "1-5, nullable"</text>
  <text x="40" y="444" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime SubmittedAt "nullable"</text>

  <!-- ReviewQuestion (6 fields -> 6x20 + 35 = 155h) -->
  <rect x="400" y="30" width="280" height="155" rx="6" fill="#161b22" stroke="#a855f7" stroke-width="1.5"/>
  <rect x="400" y="30" width="280" height="28" rx="6" fill="#a855f720"/>
  <text x="540" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">ReviewQuestion</text>
  <text x="410" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="410" y="94" fill="#f0883e" font-family="monospace" font-size="10.5">Guid CycleId FK</text>
  <text x="410" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">string Text</text>
  <text x="410" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">string Category</text>
  <text x="410" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">QuestionTypeEnum Type</text>
  <text x="410" y="174" fill="#e6edf3" font-family="monospace" font-size="10.5">int SortOrder</text>

  <!-- ReviewResponse (5 fields -> 5x20 + 35 = 135h) -->
  <rect x="400" y="220" width="280" height="135" rx="6" fill="#161b22" stroke="#a855f7" stroke-width="1.5"/>
  <rect x="400" y="220" width="280" height="28" rx="6" fill="#a855f720"/>
  <text x="540" y="239" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">ReviewResponse</text>
  <text x="410" y="264" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="410" y="284" fill="#f0883e" font-family="monospace" font-size="10.5">Guid ReviewId FK</text>
  <text x="410" y="304" fill="#f0883e" font-family="monospace" font-size="10.5">Guid QuestionId FK</text>
  <text x="410" y="324" fill="#e6edf3" font-family="monospace" font-size="10.5">int Rating "1-5, nullable"</text>
  <text x="410" y="344" fill="#e6edf3" font-family="monospace" font-size="10.5">text Comment "nullable"</text>

  <!-- PeerNomination (6 fields -> 6x20 + 35 = 155h) -->
  <rect x="400" y="390" width="310" height="155" rx="6" fill="#161b22" stroke="#a855f7" stroke-width="1.5"/>
  <rect x="400" y="390" width="310" height="28" rx="6" fill="#a855f720"/>
  <text x="555" y="409" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">PeerNomination</text>
  <text x="410" y="434" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="410" y="454" fill="#f0883e" font-family="monospace" font-size="10.5">Guid CycleId FK</text>
  <text x="410" y="474" fill="#f0883e" font-family="monospace" font-size="10.5">Guid EmployeeId FK "person being reviewed"</text>
  <text x="410" y="494" fill="#f0883e" font-family="monospace" font-size="10.5">Guid NominatedPeerId FK</text>
  <text x="410" y="514" fill="#f0883e" font-family="monospace" font-size="10.5">Guid NominatedById FK "manager"</text>
  <text x="410" y="534" fill="#e6edf3" font-family="monospace" font-size="10.5">NominationStatusEnum Status</text>

  <!-- Stub: Employee (gray, dashed) -->
  <rect x="770" y="280" width="130" height="32" rx="6" fill="#161b22" stroke="#6b7280" stroke-width="1.2" stroke-dasharray="5,3"/>
  <text x="835" y="301" text-anchor="middle" fill="#8b949e" font-size="12" font-style="italic">Employee</text>

  <!-- Relationship lines -->
  <!-- Review.CycleId -> ReviewCycle.Id (N:1) -->
  <path d="M30,324 Q15,324 15,74 Q15,74 30,74" fill="none" stroke="#a855f780" stroke-width="1.2"/>
  <text x="4" y="200" fill="#a855f7" font-size="9">N:1</text>

  <!-- ReviewQuestion.CycleId -> ReviewCycle.Id (N:1) -->
  <line x1="400" y1="94" x2="340" y2="74" stroke="#a855f780" stroke-width="1.2"/>
  <text x="364" y="78" fill="#a855f7" font-size="9">N:1</text>

  <!-- PeerNomination.CycleId -> ReviewCycle.Id (N:1) -->
  <path d="M400,454 Q370,454 370,74 Q370,74 340,74" fill="none" stroke="#a855f780" stroke-width="1.2"/>
  <text x="358" y="264" fill="#a855f7" font-size="9">N:1</text>

  <!-- ReviewResponse.ReviewId -> Review.Id (N:1) -->
  <line x1="400" y1="284" x2="340" y2="304" stroke="#a855f780" stroke-width="1.2"/>
  <text x="364" y="288" fill="#a855f7" font-size="9">N:1</text>

  <!-- ReviewResponse.QuestionId -> ReviewQuestion.Id (N:1) -->
  <path d="M680,304 Q695,304 695,74 Q695,74 680,74" fill="none" stroke="#a855f780" stroke-width="1.2"/>
  <text x="698" y="190" fill="#a855f7" font-size="9">N:1</text>

  <!-- Review.EmployeeId + ReviewerId -> Employee stub (N:1) -->
  <line x1="340" y1="344" x2="770" y2="290" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="550" y="310" fill="#484f58" font-size="9">N:1</text>
  <line x1="340" y1="364" x2="770" y2="300" stroke="#484f5860" stroke-width="1" stroke-dasharray="4,3"/>

  <!-- PeerNomination.EmployeeId + NominatedPeerId + NominatedById -> Employee stub (N:1) -->
  <line x1="710" y1="474" x2="770" y2="288" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="746" y="380" fill="#484f58" font-size="9">N:1</text>
  <line x1="710" y1="494" x2="770" y2="296" stroke="#484f5860" stroke-width="1" stroke-dasharray="4,3"/>
  <line x1="710" y1="514" x2="770" y2="304" stroke="#484f5860" stroke-width="1" stroke-dasharray="4,3"/>

  <!-- Legend -->
  <rect x="30" y="480" width="940" height="28" rx="6" fill="#161b22"/>
  <rect x="50" y="488" width="12" height="12" rx="2" fill="#a855f7"/>
  <text x="67" y="499" fill="#e6edf3" font-size="10">Performance Reviews</text>
  <rect x="210" y="488" width="12" height="12" rx="2" fill="none" stroke="#6b7280" stroke-dasharray="3,2"/>
  <text x="227" y="499" fill="#8b949e" font-size="10">Stub (other module)</text>
  <text x="370" y="499" fill="#3fb950" font-size="10">■ PK</text>
  <text x="420" y="499" fill="#f0883e" font-size="10">■ FK</text>
</svg>
</div>

#### ReviewCycle
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Setup | Open | InProgress | Calibration | Closed | Business Rules |
|-----------|------|----------|---------|-------|------|------------|-------------|--------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only | Read-only | Read-only | Read-only | Read-only | |
| Name | string | Yes | -- | Editable | Read-only | Read-only | Read-only | Read-only | e.g. "Q1 2026 Review" |
| Type | [Annual, SemiAnnual, Quarterly, Custom] | Yes | -- | Editable | Read-only | Read-only | Read-only | Read-only | |
| Perspectives | JSON array of [Self, Manager, Peer, DirectReport] | Yes | -- | Editable | Read-only | Read-only | Read-only | Read-only | Configurable per cycle |
| DepartmentScope | JSON array of DepartmentIds | No | null | Editable | Read-only | Read-only | Read-only | Read-only | null = org-wide |
| StartDate | DateTime | Yes | -- | Editable | Read-only | Read-only | Read-only | Read-only | |
| EndDate | DateTime | Yes | -- | Editable | Editable | Read-only | Read-only | Read-only | Can extend deadline while Open |
| Status | [Setup, Open, InProgress, Calibration, Closed] | Yes | Setup | Editable | Editable | Editable | Editable | Read-only | See status transitions below |
| Questions | Collection of [ReviewQuestion](#review-question) | No | -- | Add/Edit/Remove | Read-only | Read-only | Read-only | Read-only | |
| Nominations | Collection of [PeerNomination](#peer-nomination) | No | -- | Add/Edit/Remove | Read-only | Read-only | Read-only | Read-only | |

**State Diagram**

```mermaid
stateDiagram-v2
    [*] --> Setup : Create
    Setup --> Open : Open -- generates Review records
    Open --> InProgress : Start -- auto on first review started
    InProgress --> Calibration : Begin Calibration
    Calibration --> Closed : Approve Calibration
    Setup --> Cancelled : Cancel
    Open --> Cancelled : Cancel
```

| From | Allowed To | Notes |
|------|-----------|-------|
| Setup | Open | Generates [Review](#review) records for all in-scope employees. Peer nominations must be finalised. |
| Open | InProgress | All employees have been notified |
| InProgress | Calibration | All reviews should be Submitted (HR can force with overdue flagged) |
| Calibration | Closed | HR Admin approves calibrated ratings |

- **Setup -> Open:** Open -- HR Admin triggers after peer nominations are complete. Generates Review records.
- **Open -> InProgress:** Start -- automatic when the first Review moves to InProgress.
- **InProgress -> Calibration:** Begin Calibration -- HR Admin triggers (may force-advance with overdue reviews flagged).
- **Calibration -> Closed:** Approve Calibration -- HR Admin approves calibrated ratings.
- **Setup/Open -> Cancelled:** Cancel -- HR Admin can cancel a cycle that hasn't progressed past Open.

#### Review
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | NotStarted | InProgress | Submitted | Acknowledged | Business Rules |
|-----------|------|----------|---------|------------|------------|-----------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only | Read-only | Read-only | Read-only | |
| CycleId | FK -> [ReviewCycle](#reviewcycle) | Yes | -- | Read-only | Read-only | Read-only | Read-only | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | Read-only | The person being reviewed |
| ReviewerId | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | Read-only | The person giving the review |
| Type | [Self, Manager, Peer, DirectReport] | Yes | -- | Read-only | Read-only | Read-only | Read-only | Set during generation |
| Status | [NotStarted, InProgress, Submitted, Acknowledged] | Yes | NotStarted | Editable | Editable | Editable | Read-only | See status transitions below |
| OverallRating | int (1-5) | No | null | Hidden | Editable | Read-only | Read-only | Editable by HR during Calibration phase |
| SubmittedAt | DateTime | No | null | Hidden | Hidden | Read-only | Read-only | Set automatically on submission |
| Responses | Collection of [ReviewResponse](#review-response) | No | -- | Hidden | Editable | Read-only | Read-only | |

**State Diagram**

```mermaid
stateDiagram-v2
    [*] --> NotStarted : Auto-generated when cycle opens
    NotStarted --> InProgress : Start
    InProgress --> Submitted : Submit
    Submitted --> Acknowledged : Acknowledge
```

| From | Allowed To | Notes |
|------|-----------|-------|
| NotStarted | InProgress | Reviewer opens the review |
| InProgress | Submitted | All required responses must be completed |
| Submitted | Acknowledged | Employee acknowledges they've seen the results |

#### Review Question
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| CycleId | FK -> [ReviewCycle](#reviewcycle) | Yes | -- | |
| Text | string | Yes | -- | The question text |
| Category | string | No | -- | For grouping in the UI |
| Type | [Rating, Text, Both] | Yes | -- | Determines expected response format |
| SortOrder | int | Yes | 0 | Display order within the review form |

> Review questions are defined during the Setup phase of a ReviewCycle and are immutable once the cycle moves to Open.

#### Review Response
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| ReviewId | FK -> [Review](#review) | Yes | -- | |
| QuestionId | FK -> [ReviewQuestion](#review-question) | Yes | -- | |
| Rating | int (1-5) | No | null | Required when question Type is Rating or Both |
| Comment | string | No | null | Required when question Type is Text or Both |

#### Peer Nomination
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Pending | Approved | Rejected | Business Rules |
|-----------|------|----------|---------|---------|----------|----------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only | Read-only | Read-only | |
| CycleId | FK -> [ReviewCycle](#reviewcycle) | Yes | -- | Read-only | Read-only | Read-only | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | The person being reviewed |
| NominatedPeerId | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | The nominated peer reviewer |
| NominatedById | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | The manager who nominated |
| Status | [Pending, Approved, Rejected] | Yes | Pending | Editable | Read-only | Read-only | HR Admin approves/rejects |

> During Setup, managers nominate 2-3 peers per direct report. HR Admin can approve, reject, or override nominations. When the cycle transitions to Open, approved nominations generate Peer-type [Review](#review) records.

**Perspectives** are the viewpoints from which an employee is evaluated. There are four:

| Perspective | Who reviews | Description |
|-------------|------------|-------------|
| Self | The employee | Self-assessment of own performance |
| Manager | The employee's manager | Direct supervisor evaluation |
| Peer | Colleagues | Lateral feedback from people they work with |
| DirectReport | Subordinates | Upward feedback from people they manage |

HR Admin selects which perspectives to include when creating a review cycle. A simple cycle might use only Self + Manager. A full 360-degree review uses all four. The system then auto-generates the corresponding Review records for each employee based on the cycle's perspective configuration.

#### Review Generation
[^ toc](#table-of-contents)

When a ReviewCycle transitions from **Setup -> Open**, the system generates Review records:

```mermaid
flowchart LR
    TRIGGER["ReviewCycle:<br/>Setup -> Open"] --> SCOPE["Get active employees<br/><i>filtered by department</i>"]

    SCOPE --> SELF["Self Review<br/><i>1 per employee</i>"]
    SCOPE --> MGR["Manager Review<br/><i>1 per employee</i>"]
    SCOPE --> PEER["Peer Reviews<br/><i>2-3 nominated by manager</i>"]
    SCOPE --> DR["Direct Report Reviews<br/><i>1 per direct report</i>"]

    SELF --> POOL["Generated Review records<br/><i>all start as NotStarted</i>"]
    MGR --> POOL
    PEER --> POOL
    DR --> POOL
```

1. **Scope:** All active employees (filterable by department during Setup)
2. **Self reviews:** One Review per employee (Type=Self, ReviewerId=EmployeeId)
3. **Manager reviews:** One Review per employee (Type=Manager, ReviewerId=ManagerId)
4. **Peer reviews:** Manager nominates 2-3 peers per employee during Setup; HR Admin can override
5. **Direct report reviews:** Auto-generated for employees who have direct reports (ReviewerId=each direct report)

Peer reviewer nomination is the only step requiring manual input before a cycle can move from Setup to Open.

#### Calibration
[^ toc](#table-of-contents)

When a ReviewCycle transitions from **InProgress -> Calibration**:

1. All reviews must be in Submitted status (or HR Admin forces the transition with overdue reviews flagged)
2. Calibration is a web-only workflow -- HR Admin and Department Heads see rating distributions by department/manager
3. Managers can adjust OverallRating with a required justification comment (captured in AuditLog)
4. Employees see only the final post-calibration rating when the cycle moves to Closed
5. HR Admin approves the calibrated ratings to advance the cycle to Closed

### Continuous Feedback
[^ toc](#table-of-contents)

> **Summary**
>
> This enables feedback between employees outside of formal review cycles. Anyone can send praise or constructive feedback to a colleague at any time, or request feedback from someone specific. Visibility controls let the sender decide who can see the feedback -- just the recipient, the recipient's manager, or everyone. Unanswered requests automatically expire after 14 days.

<div style="max-width:100%;overflow-x:auto">
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1000 300" width="1000" height="300" style="max-width:100%;font-family:'Segoe UI',system-ui,-apple-system,sans-serif;">
  <rect width="1000" height="300" rx="8" fill="#0d1117"/>

  <!-- Feedback (7 fields -> 7x20 + 35 = 175h) -->
  <rect x="30" y="30" width="330" height="175" rx="6" fill="#161b22" stroke="#14b8a6" stroke-width="1.5"/>
  <rect x="30" y="30" width="330" height="28" rx="6" fill="#14b8a620"/>
  <text x="195" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">Feedback</text>
  <text x="40" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="40" y="94" fill="#f0883e" font-family="monospace" font-size="10.5">Guid FromId FK</text>
  <text x="40" y="114" fill="#f0883e" font-family="monospace" font-size="10.5">Guid ToId FK</text>
  <text x="40" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">text Content</text>
  <text x="40" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">FeedbackTypeEnum Type</text>
  <text x="40" y="174" fill="#e6edf3" font-family="monospace" font-size="10.5">VisibilityEnum Visibility</text>
  <text x="40" y="194" fill="#f0883e" font-family="monospace" font-size="10.5">Guid RequestId FK "nullable"</text>

  <!-- FeedbackRequest (5 fields -> 5x20 + 35 = 135h) -->
  <rect x="430" y="30" width="320" height="135" rx="6" fill="#161b22" stroke="#14b8a6" stroke-width="1.5"/>
  <rect x="430" y="30" width="320" height="28" rx="6" fill="#14b8a620"/>
  <text x="590" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">FeedbackRequest</text>
  <text x="440" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="440" y="94" fill="#f0883e" font-family="monospace" font-size="10.5">Guid RequesterId FK</text>
  <text x="440" y="114" fill="#f0883e" font-family="monospace" font-size="10.5">Guid ResponderId FK</text>
  <text x="440" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">text Message "nullable"</text>
  <text x="440" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">FRStatusEnum Status</text>

  <!-- Stub: Employee (gray, dashed) -->
  <rect x="820" y="80" width="130" height="32" rx="6" fill="#161b22" stroke="#6b7280" stroke-width="1.2" stroke-dasharray="5,3"/>
  <text x="885" y="101" text-anchor="middle" fill="#8b949e" font-size="12" font-style="italic">Employee</text>

  <!-- Relationship lines -->
  <!-- Feedback.RequestId -> FeedbackRequest.Id (N:1) -->
  <line x1="360" y1="194" x2="430" y2="74" stroke="#14b8a680" stroke-width="1.2"/>
  <text x="388" y="128" fill="#14b8a6" font-size="9">N:1</text>

  <!-- Feedback.FromId + ToId -> Employee stub (N:1) -->
  <line x1="360" y1="94" x2="820" y2="92" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="590" y="86" fill="#484f58" font-size="9">N:1</text>
  <line x1="360" y1="114" x2="820" y2="100" stroke="#484f5860" stroke-width="1" stroke-dasharray="4,3"/>

  <!-- FeedbackRequest.RequesterId + ResponderId -> Employee stub (N:1) -->
  <line x1="750" y1="94" x2="820" y2="90" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="780" y="86" fill="#484f58" font-size="9">N:1</text>
  <line x1="750" y1="114" x2="820" y2="98" stroke="#484f5860" stroke-width="1" stroke-dasharray="4,3"/>

  <!-- Legend -->
  <rect x="30" y="260" width="940" height="28" rx="6" fill="#161b22"/>
  <rect x="50" y="268" width="12" height="12" rx="2" fill="#14b8a6"/>
  <text x="67" y="279" fill="#e6edf3" font-size="10">Continuous Feedback</text>
  <rect x="210" y="268" width="12" height="12" rx="2" fill="none" stroke="#6b7280" stroke-dasharray="3,2"/>
  <text x="227" y="279" fill="#8b949e" font-size="10">Stub (other module)</text>
  <text x="370" y="279" fill="#3fb950" font-size="10">■ PK</text>
  <text x="420" y="279" fill="#f0883e" font-size="10">■ FK</text>
</svg>
</div>

#### Feedback
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| FromId | FK -> [Employee](#employee) | Yes | -- | The sender |
| ToId | FK -> [Employee](#employee) | Yes | -- | The recipient |
| Content | string | Yes | -- | |
| Type | [Praise, Constructive] | Yes | -- | |
| Visibility | [Public, Private, ManagerOnly] | Yes | Private | Controls who can see beyond sender and recipient |
| RequestId | FK -> [FeedbackRequest](#feedback-request) | No | null | Links to the request if this feedback was solicited |
| CreatedAt | DateTime | Yes | Now | |

> Feedback is immutable once created -- it cannot be edited or deleted by the sender. Feedback can be spontaneous or in response to a [FeedbackRequest](#feedback-request).

#### Feedback Request
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Pending | Completed | Declined | Expired | Business Rules |
|-----------|------|----------|---------|---------|-----------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only | Read-only | Read-only | Read-only | |
| RequesterId | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | Read-only | |
| ResponderId | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | Read-only | |
| Message | string | No | null | Read-only | Read-only | Read-only | Read-only | Optional context for the responder |
| Status | [Pending, Completed, Declined, Expired] | Yes | Pending | Editable | Read-only | Read-only | Read-only | See status transitions below |

> Visibility controls who can see the feedback beyond the sender and recipient. Feedback requests expire after 14 days (configurable).

**State Diagram**

```mermaid
stateDiagram-v2
    [*] --> Pending : Request
    Pending --> Completed : Submit
    Pending --> Declined : Decline
    Pending --> Expired : Expire -- 14 day timeout
```

| From | Allowed To | Notes |
|------|-----------|-------|
| Pending | Completed | Responder submits [Feedback](#feedback) linked to this request |
| Pending | Declined | Responder declines |
| Pending | Expired | Auto-expired after 14 days by `FeedbackRequestExpiryJob` (see [Background Job Engine](#background-job-engine)) |

### Competency Frameworks
[^ toc](#table-of-contents)

> **Summary**
>
> Competencies are the skills and behaviours expected for each job title -- for example, "Leadership" or "Safety Compliance." HR defines these competencies, sets the expected proficiency level for each role, and the system tracks how employees measure up through assessments. This helps identify skill gaps and development needs across the organisation.

<div style="max-width:100%;overflow-x:auto">
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1000 380" width="1000" height="380" style="max-width:100%;font-family:'Segoe UI',system-ui,-apple-system,sans-serif;">
  <rect width="1000" height="380" rx="8" fill="#0d1117"/>

  <!-- Competency (4 fields -> 4x20 + 35 = 115h) -->
  <rect x="30" y="30" width="250" height="115" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.5"/>
  <rect x="30" y="30" width="250" height="28" rx="6" fill="#f59e0b20"/>
  <text x="155" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">Competency</text>
  <text x="40" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="40" y="94" fill="#e6edf3" font-family="monospace" font-size="10.5">string Name</text>
  <text x="40" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">string Description</text>
  <text x="40" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">string Category</text>

  <!-- JobTitle (4 fields -> 4x20 + 35 = 115h) -->
  <rect x="30" y="180" width="250" height="115" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.5"/>
  <rect x="30" y="180" width="250" height="28" rx="6" fill="#f59e0b20"/>
  <text x="155" y="199" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">JobTitle</text>
  <text x="40" y="224" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="40" y="244" fill="#e6edf3" font-family="monospace" font-size="10.5">string Name "normalized title"</text>
  <text x="40" y="264" fill="#e6edf3" font-family="monospace" font-size="10.5">string SageTitle "raw from Sage"</text>
  <text x="40" y="284" fill="#e6edf3" font-family="monospace" font-size="10.5">string JobLevel "nullable"</text>

  <!-- RoleCompetency (4 fields -> 4x20 + 35 = 115h) -->
  <rect x="360" y="30" width="260" height="115" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.5"/>
  <rect x="360" y="30" width="260" height="28" rx="6" fill="#f59e0b20"/>
  <text x="490" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">RoleCompetency</text>
  <text x="370" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="370" y="94" fill="#f0883e" font-family="monospace" font-size="10.5">Guid JobTitleId FK</text>
  <text x="370" y="114" fill="#f0883e" font-family="monospace" font-size="10.5">Guid CompetencyId FK</text>
  <text x="370" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">int ExpectedLevel "1-5"</text>

  <!-- CompetencyAssessment (7 fields -> 7x20 + 35 = 175h) -->
  <rect x="360" y="180" width="310" height="175" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.5"/>
  <rect x="360" y="180" width="310" height="28" rx="6" fill="#f59e0b20"/>
  <text x="515" y="199" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">CompetencyAssessment</text>
  <text x="370" y="224" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="370" y="244" fill="#f0883e" font-family="monospace" font-size="10.5">Guid EmployeeId FK</text>
  <text x="370" y="264" fill="#f0883e" font-family="monospace" font-size="10.5">Guid CompetencyId FK</text>
  <text x="370" y="284" fill="#e6edf3" font-family="monospace" font-size="10.5">int Level "1-5"</text>
  <text x="370" y="304" fill="#f0883e" font-family="monospace" font-size="10.5">Guid AssessedById FK</text>
  <text x="370" y="324" fill="#f0883e" font-family="monospace" font-size="10.5">Guid ReviewId FK "nullable"</text>
  <text x="370" y="344" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime AssessedAt</text>

  <!-- Stub: Employee (gray, dashed) -->
  <rect x="750" y="200" width="130" height="32" rx="6" fill="#161b22" stroke="#6b7280" stroke-width="1.2" stroke-dasharray="5,3"/>
  <text x="815" y="221" text-anchor="middle" fill="#8b949e" font-size="12" font-style="italic">Employee</text>

  <!-- Stub: Review (gray, dashed) -->
  <rect x="750" y="260" width="130" height="32" rx="6" fill="#161b22" stroke="#6b7280" stroke-width="1.2" stroke-dasharray="5,3"/>
  <text x="815" y="281" text-anchor="middle" fill="#8b949e" font-size="12" font-style="italic">Review</text>

  <!-- Relationship lines -->
  <!-- RoleCompetency.CompetencyId -> Competency.Id (N:1) -->
  <line x1="360" y1="114" x2="280" y2="74" stroke="#f59e0b80" stroke-width="1.2"/>
  <text x="314" y="88" fill="#f59e0b" font-size="9">N:1</text>

  <!-- RoleCompetency.JobTitleId -> JobTitle.Id (N:1) -->
  <line x1="360" y1="94" x2="280" y2="224" stroke="#f59e0b80" stroke-width="1.2"/>
  <text x="314" y="164" fill="#f59e0b" font-size="9">N:1</text>

  <!-- CompetencyAssessment.CompetencyId -> Competency.Id (N:1) -->
  <path d="M360,264 Q320,264 320,74 Q320,74 280,74" fill="none" stroke="#f59e0b80" stroke-width="1.2"/>
  <text x="308" y="170" fill="#f59e0b" font-size="9">N:1</text>

  <!-- CompetencyAssessment.EmployeeId + AssessedById -> Employee stub (N:1) -->
  <line x1="670" y1="244" x2="750" y2="212" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="704" y="222" fill="#484f58" font-size="9">N:1</text>
  <line x1="670" y1="304" x2="750" y2="220" stroke="#484f5860" stroke-width="1" stroke-dasharray="4,3"/>

  <!-- CompetencyAssessment.ReviewId -> Review stub (N:1) -->
  <line x1="670" y1="324" x2="750" y2="276" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="704" y="294" fill="#484f58" font-size="9">N:1</text>

  <!-- Legend -->
  <rect x="30" y="340" width="940" height="28" rx="6" fill="#161b22"/>
  <rect x="50" y="348" width="12" height="12" rx="2" fill="#f59e0b"/>
  <text x="67" y="359" fill="#e6edf3" font-size="10">Competencies &amp; PIPs</text>
  <rect x="210" y="348" width="12" height="12" rx="2" fill="none" stroke="#6b7280" stroke-dasharray="3,2"/>
  <text x="227" y="359" fill="#8b949e" font-size="10">Stub (other module)</text>
  <text x="370" y="359" fill="#3fb950" font-size="10">■ PK</text>
  <text x="420" y="359" fill="#f0883e" font-size="10">■ FK</text>
</svg>
</div>

#### Competency
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| Name | string | Yes | -- | e.g. "Leadership", "Safety Compliance" |
| Description | string | No | -- | |
| Category | string | No | -- | For grouping in the UI |

> Competencies are defined by HR Admin and are shared across the organisation. They are linked to specific job titles via [RoleCompetency](#role-competency).

#### JobTitle
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| Name | string | Yes | -- | Normalised title, e.g. "Senior Engineer" |
| SageTitle | string | Yes | -- | Raw title from Sage, for mapping |
| JobLevel | string | No | null | |

> [Employee](#employee).Title is mapped to a JobTitle record during Sage sync. New unique titles from Sage are auto-created as JobTitle records; HR Admin then maps them to competency profiles.

#### Role Competency
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| JobTitleId | FK -> [JobTitle](#job-title) | Yes | -- | |
| CompetencyId | FK -> [Competency](#competency) | Yes | -- | |
| ExpectedLevel | int (1-5) | Yes | -- | The proficiency level expected for this role |

> Links competencies to job titles with expected proficiency levels. Managed by HR Admin.

#### Competency Assessment
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | |
| CompetencyId | FK -> [Competency](#competency) | Yes | -- | |
| Level | int (1-5) | Yes | -- | Assessed proficiency level |
| AssessedById | FK -> [Employee](#employee) | Yes | -- | |
| ReviewId | FK -> [Review](#review) | No | null | Can be linked to a formal review |
| AssessedAt | DateTime | Yes | Now | |

> Assessments can happen during reviews or independently. Immutable once created -- a new assessment supersedes the old one. Tracked in [AuditLog](#audit-log).

### Performance Improvement Plans (PIPs)
[^ toc](#table-of-contents)

> **Summary**
>
> A Performance Improvement Plan is a formal process for employees who are underperforming. HR or a manager creates a PIP with a clear reason, specific improvement goals, a timeframe, and regular check-in dates. The system tracks every step with a full audit trail, which is critical because PIP records may be needed as evidence in labour disputes or disciplinary proceedings.

<div style="max-width:100%;overflow-x:auto">
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1000 340" width="1000" height="340" style="max-width:100%;font-family:'Segoe UI',system-ui,-apple-system,sans-serif;">
  <rect width="1000" height="340" rx="8" fill="#0d1117"/>

  <!-- PIP (7 fields -> 7x20 + 35 = 175h) -->
  <rect x="30" y="30" width="300" height="175" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.5"/>
  <rect x="30" y="30" width="300" height="28" rx="6" fill="#f59e0b20"/>
  <text x="180" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">PIP</text>
  <text x="40" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="40" y="94" fill="#f0883e" font-family="monospace" font-size="10.5">Guid EmployeeId FK</text>
  <text x="40" y="114" fill="#f0883e" font-family="monospace" font-size="10.5">Guid InitiatedById FK</text>
  <text x="40" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">text Reason</text>
  <text x="40" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime StartDate</text>
  <text x="40" y="174" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime EndDate</text>
  <text x="40" y="194" fill="#e6edf3" font-family="monospace" font-size="10.5">PIPStatusEnum Status</text>

  <!-- PIPGoal (6 fields -> 6x20 + 35 = 155h) -->
  <rect x="400" y="30" width="280" height="155" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.5"/>
  <rect x="400" y="30" width="280" height="28" rx="6" fill="#f59e0b20"/>
  <text x="540" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">PIPGoal</text>
  <text x="410" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="410" y="94" fill="#f0883e" font-family="monospace" font-size="10.5">Guid PIPId FK</text>
  <text x="410" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">string Title</text>
  <text x="410" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">string Target</text>
  <text x="410" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">PIPGoalStatusEnum Status</text>
  <text x="410" y="174" fill="#e6edf3" font-family="monospace" font-size="10.5">int SortOrder</text>

  <!-- PIPCheckIn (5 fields -> 5x20 + 35 = 135h) -->
  <rect x="400" y="220" width="280" height="135" rx="6" fill="#161b22" stroke="#f59e0b" stroke-width="1.5"/>
  <rect x="400" y="220" width="280" height="28" rx="6" fill="#f59e0b20"/>
  <text x="540" y="239" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">PIPCheckIn</text>
  <text x="410" y="264" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="410" y="284" fill="#f0883e" font-family="monospace" font-size="10.5">Guid PIPId FK</text>
  <text x="410" y="304" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime Date</text>
  <text x="410" y="324" fill="#e6edf3" font-family="monospace" font-size="10.5">text Notes</text>
  <text x="410" y="344" fill="#e6edf3" font-family="monospace" font-size="10.5">ProgressEnum Progress</text>

  <!-- Stub: Employee (gray, dashed) -->
  <rect x="770" y="80" width="130" height="32" rx="6" fill="#161b22" stroke="#6b7280" stroke-width="1.2" stroke-dasharray="5,3"/>
  <text x="835" y="101" text-anchor="middle" fill="#8b949e" font-size="12" font-style="italic">Employee</text>

  <!-- Relationship lines -->
  <!-- PIPGoal.PIPId -> PIP.Id (N:1) -->
  <line x1="400" y1="94" x2="330" y2="74" stroke="#f59e0b80" stroke-width="1.2"/>
  <text x="358" y="78" fill="#f59e0b" font-size="9">N:1</text>

  <!-- PIPCheckIn.PIPId -> PIP.Id (N:1) -->
  <path d="M400,284 Q370,284 370,74 Q370,74 330,74" fill="none" stroke="#f59e0b80" stroke-width="1.2"/>
  <text x="358" y="180" fill="#f59e0b" font-size="9">N:1</text>

  <!-- PIP.EmployeeId + InitiatedById -> Employee stub (N:1) -->
  <line x1="330" y1="94" x2="770" y2="92" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="550" y="86" fill="#484f58" font-size="9">N:1</text>
  <line x1="330" y1="114" x2="770" y2="100" stroke="#484f5860" stroke-width="1" stroke-dasharray="4,3"/>

  <!-- Legend -->
  <rect x="30" y="300" width="940" height="28" rx="6" fill="#161b22"/>
  <rect x="50" y="308" width="12" height="12" rx="2" fill="#f59e0b"/>
  <text x="67" y="319" fill="#e6edf3" font-size="10">Competencies &amp; PIPs</text>
  <rect x="210" y="308" width="12" height="12" rx="2" fill="none" stroke="#6b7280" stroke-dasharray="3,2"/>
  <text x="227" y="319" fill="#8b949e" font-size="10">Stub (other module)</text>
  <text x="370" y="319" fill="#3fb950" font-size="10">■ PK</text>
  <text x="420" y="319" fill="#f0883e" font-size="10">■ FK</text>
</svg>
</div>

#### PIP
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Draft | Active | Extended | Completed | Terminated | Business Rules |
|-----------|------|----------|---------|-------|--------|----------|-----------|------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only | Read-only | Read-only | Read-only | Read-only | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | Read-only | Read-only | Set on creation |
| InitiatedById | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | Read-only | Read-only | Manager or HR who created it |
| Reason | string | Yes | -- | Editable | Read-only | Read-only | Read-only | Read-only | Justification for the PIP |
| StartDate | DateTime | Yes | -- | Editable | Read-only | Read-only | Read-only | Read-only | |
| EndDate | DateTime | Yes | -- | Editable | Editable | Editable | Read-only | Read-only | Can be extended |
| Status | [Draft, Active, Extended, Completed, Terminated] | Yes | Draft | Editable | Editable | Editable | Read-only | Read-only | See status transitions below |
| Goals | Collection of [PIPGoal](#pip-goal) | Yes | -- | Add/Edit/Remove | Editable | Editable | Read-only | Read-only | At least 1 required |
| CheckIns | Collection of [PIPCheckIn](#pip-check-in) | No | -- | Hidden | Add | Add | Read-only | Read-only | |

> PIP data may surface in labor disputes. Every change is tracked in [AuditLog](#audit-log). PIP records are never deleted.

**State Diagram**

```mermaid
stateDiagram-v2
    [*] --> Draft : Create
    Draft --> Active : Activate
    Active --> Extended : Extend
    Active --> Completed : Complete
    Active --> Terminated : Terminate
    Extended --> Completed : Complete
    Extended --> Terminated : Terminate
```

| From | Allowed To | Notes |
|------|-----------|-------|
| Draft | Active | At least 1 PIPGoal required, Reason must be set |
| Active | Extended | EndDate is moved forward, reason captured in AuditLog |
| Active | Completed | All PIPGoals should be Met |
| Active | Terminated | Employee dismissed or PIP abandoned |
| Extended | Completed | All PIPGoals should be Met |
| Extended | Terminated | |

#### PIP Goal
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Draft (parent) | Active (parent) | Extended (parent) | Completed (parent) | Terminated (parent) | Business Rules |
|-----------|------|----------|---------|----------------|-----------------|-------------------|--------------------|--------------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only | Read-only | Read-only | Read-only | Read-only | |
| PIPId | FK -> [PIP](#pip) | Yes | -- | Read-only | Read-only | Read-only | Read-only | Read-only | |
| Title | string | Yes | -- | Editable | Read-only | Read-only | Read-only | Read-only | |
| Target | string | Yes | -- | Editable | Read-only | Read-only | Read-only | Read-only | Measurable success criteria |
| Status | [NotStarted, InProgress, Met, NotMet] | Yes | NotStarted | Editable | Editable | Editable | Read-only | Read-only | Individual status changes tracked in AuditLog |
| SortOrder | int | Yes | 0 | Editable | Editable | Editable | Read-only | Read-only | |

> Each PIP has 1+ goals as separate records for proper audit trail -- individual goal status changes are tracked in [AuditLog](#audit-log).

#### PIP Check-In
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| PIPId | FK -> [PIP](#pip) | Yes | -- | |
| Date | DateTime | Yes | Now | |
| Notes | string | Yes | -- | |
| Progress | [OnTrack, NeedsImprovement, Insufficient] | Yes | -- | |

> Check-ins are immutable once created. They serve as a timestamped record of progress during the PIP. Scheduled via `PIPCheckInReminderJob` (see [Background Job Engine](#background-job-engine)).

### WhatsApp Channel Entities
[^ toc](#table-of-contents)

> **Summary**
>
> This tracks every WhatsApp conversation between the system and an employee. Each conversation is a "session" that records which action the employee is performing (e.g., updating a goal or submitting a review), what step they are on, and every message exchanged. Sessions automatically expire after 30 minutes of inactivity to keep things tidy.

<div style="max-width:100%;overflow-x:auto">
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1000 300" width="1000" height="300" style="max-width:100%;font-family:'Segoe UI',system-ui,-apple-system,sans-serif;">
  <rect width="1000" height="300" rx="8" fill="#0d1117"/>

  <!-- ConversationSession (7 fields -> 7x20 + 35 = 175h) -->
  <rect x="30" y="30" width="310" height="175" rx="6" fill="#161b22" stroke="#f97316" stroke-width="1.5"/>
  <rect x="30" y="30" width="310" height="28" rx="6" fill="#f9731620"/>
  <text x="185" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">ConversationSession</text>
  <text x="40" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="40" y="94" fill="#f0883e" font-family="monospace" font-size="10.5">Guid EmployeeId FK</text>
  <text x="40" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">string PhoneNumber</text>
  <text x="40" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">SessionStatus Status</text>
  <text x="40" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">string CurrentFlowId "nullable"</text>
  <text x="40" y="174" fill="#e6edf3" font-family="monospace" font-size="10.5">string FlowState "JSON, nullable"</text>
  <text x="40" y="194" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime LastActivityAt</text>

  <!-- MessageLog (6 fields -> 6x20 + 35 = 155h) -->
  <rect x="420" y="30" width="290" height="155" rx="6" fill="#161b22" stroke="#f97316" stroke-width="1.5"/>
  <rect x="420" y="30" width="290" height="28" rx="6" fill="#f9731620"/>
  <text x="565" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">MessageLog</text>
  <text x="430" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="430" y="94" fill="#e6edf3" font-family="monospace" font-size="10.5">MessageDirection Direction</text>
  <text x="430" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">string PhoneNumber</text>
  <text x="430" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">string MessageText</text>
  <text x="430" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime Timestamp</text>
  <text x="430" y="174" fill="#f0883e" font-family="monospace" font-size="10.5">Guid SessionId FK "nullable"</text>

  <!-- Stub: Employee (gray, dashed) -->
  <rect x="800" y="80" width="130" height="32" rx="6" fill="#161b22" stroke="#6b7280" stroke-width="1.2" stroke-dasharray="5,3"/>
  <text x="865" y="101" text-anchor="middle" fill="#8b949e" font-size="12" font-style="italic">Employee</text>

  <!-- Relationship lines -->
  <!-- MessageLog.SessionId -> ConversationSession.Id (N:1) -->
  <line x1="420" y1="174" x2="340" y2="74" stroke="#f9731680" stroke-width="1.2"/>
  <text x="374" y="118" fill="#f97316" font-size="9">N:1</text>

  <!-- ConversationSession.EmployeeId -> Employee stub (N:1) -->
  <line x1="340" y1="94" x2="800" y2="96" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="570" y="88" fill="#484f58" font-size="9">N:1</text>

  <!-- Legend -->
  <rect x="30" y="260" width="940" height="28" rx="6" fill="#161b22"/>
  <rect x="50" y="268" width="12" height="12" rx="2" fill="#f97316"/>
  <text x="67" y="279" fill="#e6edf3" font-size="10">WhatsApp Channel</text>
  <rect x="200" y="268" width="12" height="12" rx="2" fill="none" stroke="#6b7280" stroke-dasharray="3,2"/>
  <text x="217" y="279" fill="#8b949e" font-size="10">Stub (other module)</text>
  <text x="360" y="279" fill="#3fb950" font-size="10">■ PK</text>
  <text x="410" y="279" fill="#f0883e" font-size="10">■ FK</text>
</svg>
</div>

#### Conversation Session
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Active | Completed | Expired | Business Rules |
|-----------|------|----------|---------|--------|-----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only | Read-only | Read-only | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | |
| PhoneNumber | string | Yes | -- | Read-only | Read-only | Read-only | WhatsApp phone number |
| Status | [Active, Completed, Expired] | Yes | Active | Editable | Read-only | Read-only | |
| CurrentFlowId | string | No | null | Editable | Read-only | Read-only | Identifies the active conversation flow |
| FlowState | JSON string | No | null | Editable | Read-only | Read-only | Flow-specific state blob, cleared on complete/expire |
| LastActivityAt | DateTime | Yes | Now | Editable | Read-only | Read-only | Updated on each interaction |

> Sessions automatically expire after 30 minutes of inactivity via the `SessionExpiryJob` (see [Background Job Engine](#background-job-engine)). Only one Active session per employee at a time.

**State Diagram**

```mermaid
stateDiagram-v2
    [*] --> Active : Start
    Active --> Completed : Complete
    Active --> Expired : Expire -- 30 min inactivity timeout
```

Session timeout is configurable (default: 30 minutes). Expiry is triggered by the `SessionExpiryJob` Hangfire recurring job (see [Background Job Engine](#background-job-engine)) that checks `LastActivityAt` every 5 minutes. Expired sessions discard uncommitted flow data. The employee can restart the flow from the main menu.

#### Message Log
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Business Rules |
|-----------|------|----------|---------|----------------|
| Id | Guid (PK) | Yes | Auto | |
| Direction | [Inbound, Outbound] | Yes | -- | |
| PhoneNumber | string | Yes | -- | WhatsApp phone number |
| MessageText | string | Yes | -- | Message content |
| Timestamp | DateTime | Yes | Now | |
| SessionId | FK -> [ConversationSession](#conversation-session) | No | null | null for messages outside a session |

> Message logs are immutable -- they serve as a complete record of all WhatsApp communication.

## Notifications
[^ toc](#table-of-contents)

> **Summary**
>
> The notification system keeps everyone informed about what needs their attention. It sends reminders about upcoming review deadlines, alerts when feedback is received, PIP check-in reminders, and sync error reports for HR. Notifications are delivered through each employee's preferred channel -- an in-app bell for web users, WhatsApp messages for field workers, or email for critical alerts. Failed deliveries are automatically retried up to three times.

<div style="max-width:100%;overflow-x:auto">
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1000 310" width="1000" height="310" style="max-width:100%;font-family:'Segoe UI',system-ui,-apple-system,sans-serif;">
  <rect width="1000" height="310" rx="8" fill="#0d1117"/>

  <!-- Notification (10 fields -> 10x20 + 35 = 235h) -->
  <rect x="30" y="30" width="340" height="235" rx="6" fill="#161b22" stroke="#ef4444" stroke-width="1.5"/>
  <rect x="30" y="30" width="340" height="28" rx="6" fill="#ef444420"/>
  <text x="200" y="49" text-anchor="middle" fill="#e6edf3" font-size="13" font-weight="700">Notification</text>
  <text x="40" y="74" fill="#3fb950" font-family="monospace" font-size="10.5">Guid Id PK</text>
  <text x="40" y="94" fill="#f0883e" font-family="monospace" font-size="10.5">Guid RecipientEmployeeId FK</text>
  <text x="40" y="114" fill="#e6edf3" font-family="monospace" font-size="10.5">NotificationChannel Channel</text>
  <text x="40" y="134" fill="#e6edf3" font-family="monospace" font-size="10.5">NotificationStatus Status</text>
  <text x="40" y="154" fill="#e6edf3" font-family="monospace" font-size="10.5">string Subject</text>
  <text x="40" y="174" fill="#e6edf3" font-family="monospace" font-size="10.5">string MessageContent</text>
  <text x="40" y="194" fill="#e6edf3" font-family="monospace" font-size="10.5">int RetryCount "default 0, max 3"</text>
  <text x="40" y="214" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime SentAt "nullable"</text>
  <text x="40" y="234" fill="#e6edf3" font-family="monospace" font-size="10.5">DateTime DeliveredAt "nullable"</text>
  <text x="40" y="254" fill="#e6edf3" font-family="monospace" font-size="10.5">string FailureReason "nullable"</text>

  <!-- Stub: Employee (gray, dashed) -->
  <rect x="480" y="80" width="130" height="32" rx="6" fill="#161b22" stroke="#6b7280" stroke-width="1.2" stroke-dasharray="5,3"/>
  <text x="545" y="101" text-anchor="middle" fill="#8b949e" font-size="12" font-style="italic">Employee</text>

  <!-- Relationship lines -->
  <!-- Notification.RecipientEmployeeId -> Employee stub (N:1) -->
  <line x1="370" y1="94" x2="480" y2="96" stroke="#484f58" stroke-width="1" stroke-dasharray="4,3"/>
  <text x="420" y="88" fill="#484f58" font-size="9">N:1</text>

  <!-- Legend -->
  <rect x="30" y="275" width="940" height="28" rx="6" fill="#161b22"/>
  <rect x="50" y="283" width="12" height="12" rx="2" fill="#ef4444"/>
  <text x="67" y="294" fill="#e6edf3" font-size="10">Notifications</text>
  <rect x="170" y="283" width="12" height="12" rx="2" fill="none" stroke="#6b7280" stroke-dasharray="3,2"/>
  <text x="187" y="294" fill="#8b949e" font-size="10">Stub (other module)</text>
  <text x="330" y="294" fill="#3fb950" font-size="10">■ PK</text>
  <text x="380" y="294" fill="#f0883e" font-size="10">■ FK</text>
</svg>
</div>

#### Notification
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Pending | Sent | Delivered | Failed | Business Rules |
|-----------|------|----------|---------|---------|------|-----------|--------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only | Read-only | Read-only | Read-only | |
| RecipientEmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only | Read-only | Read-only | Read-only | |
| Channel | [WhatsApp, Email] | Yes | -- | Read-only | Read-only | Read-only | Read-only | Based on employee's PreferredChannel |
| Status | [Pending, Sent, Delivered, Failed] | Yes | Pending | Editable | Editable | Read-only | Editable | Failed can be retried |
| Subject | string | Yes | -- | Read-only | Read-only | Read-only | Read-only | |
| MessageContent | string | Yes | -- | Read-only | Read-only | Read-only | Read-only | |
| RetryCount | int | Yes | 0 | Read-only | Read-only | Read-only | Editable | Max 3 retries |
| SentAt | DateTime | No | null | Hidden | Read-only | Read-only | Read-only | Set when sent |
| DeliveredAt | DateTime | No | null | Hidden | Hidden | Read-only | Read-only | Set when delivered |
| FailureReason | string | No | null | Hidden | Hidden | Hidden | Read-only | Reason for last failure |

> Notifications are created by the system (never manually). Failed deliveries are automatically retried up to 3 times via the `NotificationRetryJob` (see [Background Job Engine](#background-job-engine)).

### Notification Triggers
[^ toc](#table-of-contents)

| Event | Recipients | Channel |
|-------|-----------|---------|
| Review cycle opened | All employees in scope | WhatsApp template + web in-app |
| Review deadline approaching (3 days, 1 day) | Employees with incomplete reviews | WhatsApp template + email |
| Feedback received | Recipient | WhatsApp message + web in-app |
| Feedback requested | Responder | WhatsApp message + web in-app |
| Goal deadline approaching | Goal owner | WhatsApp template + web in-app |
| PIP check-in due | Employee + Manager | WhatsApp template + email |
| Sage sync completed with errors | HR Admin | Email + web in-app |
| Manager change during active cycle | HR Admin | Email + web in-app |

### Delivery Strategy
[^ toc](#table-of-contents)

```mermaid
flowchart TD
    BG["⏰ Hangfire: NotificationDispatchJob<br/><i>recurring, every 30s</i>"] --> FETCH["Fetch pending notifications"]
    FETCH --> CH{Preferred Channel?}

    CH -->|Web| WEB["🔔 In-app notification bell"]
    CH -->|WhatsApp| WACHECK{Template or<br/>in-flow?}
    CH -->|Email| EMAIL["📧 Email delivery"]

    WACHECK -->|Proactive| TPL["📱 WhatsApp template message<br/><i>pre-approved by Meta</i>"]
    WACHECK -->|In-flow| INT["📱 WhatsApp interactive message"]

    WEB --> STATUS["Update delivery status"]
    TPL --> STATUS
    INT --> STATUS
    EMAIL --> STATUS

    STATUS --> FAIL{Delivered?}
    FAIL -->|Yes| DONE["✅ Mark Delivered"]
    FAIL -->|No| RETRY{Retries < 3?}
    RETRY -->|Yes| BACK["🔄 Retry with<br/>exponential backoff"]
    RETRY -->|No| FAILED["❌ Mark Failed"]
    BACK --> STATUS
```

- Web channel: In-app notification bell (stored in DB, fetched on page load)
- WhatsApp: Template messages for proactive notifications (require pre-approval from Meta), interactive messages for in-flow notifications
- Email: Fallback for web-only users and critical HR Admin alerts
- Failed deliveries retry up to 3 times with exponential backoff
- WhatsApp Cloud API rate limits: batch outbound messages, respect per-phone and per-business throughput limits
- Notification delivery is handled by the `NotificationDispatchJob` (see [Background Job Engine](#background-job-engine)), a Hangfire recurring job that polls the Notification table every 30 seconds for pending/scheduled items.

## Web Frontend Design
[^ toc](#table-of-contents)

> **Summary**
>
> This section describes the look, feel, and layout of the web application used by office staff, HR, department heads, and executives. It covers the colour scheme (based on the Irvine's Africa brand), the navigation sidebar, the dashboard that surfaces urgent action items, and how the interface adapts to show each role only what they need. The goal is a modern, professional app that tells users exactly what needs their attention the moment they log in.

The web frontend is a Blazor WebAssembly SPA using MudBlazor components, themed to match the Irvine's Africa brand identity. It serves the white collar workforce (20%) and all administrative roles (HR Admin, Department Heads, Executives).

### Design Principles
[^ toc](#table-of-contents)

- **Modern/Warm** -- professional but approachable. Soft rounded corners, subtle shadows, friendly typography. Not sterile corporate, not casual startup.
- **Action-oriented** -- the dashboard surfaces what needs attention right now. Users open the app and immediately see what to do.
- **Role-adaptive** -- the same app adapts to each role by showing only what that role can access. No locked/greyed-out features.
- **Consistent** -- MudBlazor components used throughout. Custom styling via MudTheme, not ad-hoc CSS overrides.

### Colour Palette
[^ toc](#table-of-contents)

Derived from the Irvine's Africa brand (navy + gold) and extended for a modern UI:

| Token | Hex | Usage |
|-------|-----|-------|
| Navy (Primary Dark) | `#0f1d32` | Sidebar background, dark surfaces |
| Navy Light | `#162640` | Sidebar gradient end, hover states |
| Gold (Primary Accent) | `#FFC737` | Primary actions (buttons, CTAs), active nav indicator, progress bars |
| Gold Hover | `#f59e0b` | Button hover, gold gradient end |
| Blue (Secondary) | `#3b82f6` | Secondary actions, links, informational indicators |
| Content Background | `#fafbfd` | Main content area background |
| Card Background | `#ffffff` | Card/panel surfaces |
| Card Border Shadow | `rgba(15,29,50,0.06)` | Subtle card elevation |
| Text Primary | `#0f1d32` | Headings, emphasis text |
| Text Secondary | `#64748b` | Body text, descriptions |
| Text Muted | `#94a8c4` | Labels, timestamps, sidebar inactive text |
| Sidebar Divider | `#1e3350` | Sidebar section separators |
| Status: Success | `#22c55e` | On track, completed, positive trends |
| Status: Warning | `#f59e0b` | Needs attention, approaching deadline |
| Status: Danger | `#ef4444` | Overdue, urgent, critical |
| Status: Info | `#3b82f6` | Informational, in progress |

These map directly to a MudBlazor `MudTheme` configuration with both light and dark palettes.

### Dashboard (Home)
[^ toc](#table-of-contents)

The dashboard is the default landing page, designed as a command centre:

**1. Header bar**
- Personalised greeting: "Good morning, {FirstName}"
- Current date
- Search bar with Ctrl+K shortcut hint
- Notification bell with unread count badge

**2. Action Items inbox**
- Gold left border for visual prominence
- Prioritised list of items needing the user's attention
- Each item: severity indicator (red/amber/blue dot), title, context line, clickable "View ->" link
- Colour-coded backgrounds per severity: red tint (`#fef2f2`), amber tint (`#fffbeb`), blue tint (`#eff6ff`)
- Items sourced from: overdue PIPs, approaching deadlines, pending reviews, feedback requests, sync errors

**3. Stat cards** (4-column grid)
- Each card: coloured top border (3px), metric label, large number, trend indicator
- Cards adapt per role (HR Admin sees org-wide stats, Manager sees team stats, Employee sees personal stats)

**4. Review cycle progress**
- Per-department progress bars with completion percentages
- Colour-coded: green (>75%), gold (50-75%), red (<50%)

**5. Recent activity feed**
- Chronological stream of recent actions across the system
- Colour-coded dots per activity type
- Shows: reviews submitted, feedback given, goal updates, PIP alerts

**Visual mockup -- Manager Dashboard:**

![Manager Dashboard Mockup](../../mockups/images/manager-dashboard.png)

*Interactive version: [manager-dashboard.html](../../mockups/manager-dashboard.html)*

### Theming
[^ toc](#table-of-contents)

Built into the MudBlazor `MudTheme` from day one:

- **Light mode** -- white/light grey content area, navy sidebar (sidebar stays dark in both modes)
- **Dark mode** -- dark content area (`#0f1629`), slightly darker sidebar, cards become dark surfaces (`#1e293b`), text inverts to light
- **Sidebar stays dark in both modes** -- the navy sidebar is a brand anchor, it doesn't change between themes
- **Toggle** -- in sidebar footer, persisted to user preferences via `localStorage`
- **MudBlazor approach** -- single `MudThemeProvider` with `PaletteLight` and `PaletteDark` configurations, switched via `IsDarkMode` binding

### Role-Based UI Adaptation
[^ toc](#table-of-contents)

The sidebar navigation is structured into groups. Each item is visible only to the roles listed:

| Group | Item | Route | Visible To | Notes |
|-------|------|-------|-----------|-------|
| -- | Dashboard | `/` | All | Content scopes to user's access level |
| Organisation | Directory | `/employees` | Manager, Department Head, HR Admin, Executive | Employee lookup and PMS-owned field editing |
| Organisation | Departments | `/departments` | Manager, Department Head, HR Admin, Executive | Department overview and head assignment |
| Goals | Goals | `/goals` | All | Employees see own goals; Managers see team goals |
| Administration | Data Sync | `/admin/sync` | HR Admin | Excel upload for Sage data sync |

Future phases will add:

| Group | Item | Route | Visible To | Phase |
|-------|------|-------|-----------|-------|
| Reviews | Reviews | `/reviews` | All | 2 |
| Feedback | Feedback | `/feedback` | All | 3 |
| Competencies | Competencies | `/competencies` | HR Admin | 4 |
| Administration | PIPs | `/admin/pips` | Manager, HR Admin | 4 |
| Analytics | Analytics | `/analytics` | HR Admin, Executive | 5 |

The Administration group only appears for HR Admin. The Organisation group only appears for Manager and above. Groups with no visible items for the current user are hidden entirely.

Employees who need to reference colleagues (e.g. selecting a peer for feedback) will use contextual pickers within specific forms, not the directory.

### Component Library
[^ toc](#table-of-contents)

All UI is built with MudBlazor components, themed via `MudTheme`:

| Component | MudBlazor | Usage |
|-----------|-----------|-------|
| Sidebar | `MudNavMenu` + `MudDrawer` | Navigation |
| Stat cards | `MudCard` | Dashboard metrics |
| Action items | `MudList` + `MudListItem` | Inbox items |
| Progress bars | `MudProgressLinear` | Review cycle progress, goal progress |
| Data tables | `MudDataGrid` | Employee lists, review lists, goal lists |
| Forms | `MudForm` + `MudTextField` + `MudSelect` | Goal creation, review submission, PIP setup |
| Dialogs | `MudDialog` | Confirmations, quick actions |
| Notifications | `MudSnackbar` | Toast notifications |
| Charts | Blazor-ApexCharts | Analytics, rating distributions, competency gaps (MudChart too limited) |
| Breadcrumbs | `MudBreadcrumbs` | Page hierarchy navigation |
| Tabs | `MudTabs` | Multi-view pages (e.g. employee profile tabs) |

Custom components are only created when MudBlazor doesn't provide the needed pattern. The theme handles all colour, spacing, and border-radius consistency.

### Entity Page Pattern
[^ toc](#table-of-contents)

Every entity in the system follows a consistent three-component page pattern: **List**, **Detail** (unified View/Edit/New). This ensures users learn one interaction model and apply it everywhere.

#### Page Structure
[^ toc](#table-of-contents)

| Page | Route | Purpose |
|------|-------|---------|
| List | `/goals` | Table of all records. Click a row to open Detail. New button opens Detail in New mode. |
| Detail | `/goals/new` | New mode -- all fields editable, status defaults shown |
| Detail | `/goals/{id}` | View mode -- all fields read-only, Edit and Delete buttons in header |
| Detail | `/goals/{id}/edit` | Edit mode -- fields editable per status-based rules (see data model tables) |

This pattern applies to all entities: Goals, Reviews, Feedback, PIPs, Competencies, etc.

#### Full CRUD Requirement
[^ toc](#table-of-contents)

Every entity must ship with complete CRUD capability as part of its implementation phase. No partial implementations -- when a new entity is built, it must include Create, Read (list + detail), Update, and Delete from day one. This prevents accumulating UI debt where users can create records but not edit or remove them.

#### Detail Page: Three Modes
[^ toc](#table-of-contents)

The Detail page is a **single Blazor component** that handles all three modes (View, Edit, New) with a unified layout. The same fields are always shown in the same positions -- only their editability changes.

| Mode | Entry Point | Fields | Actions |
|------|-------------|--------|---------|
| **View** | Click row in List | All fields displayed read-only | Edit, Delete |
| **Edit** | Click Edit button in View | Fields editable per entity status (see data model) | Save, Cancel (reverts to View) |
| **New** | Click New button in List | All definition fields editable, status/progress shown as defaults | Create, Cancel (returns to List) |

**Edit toggles in-place** -- the user stays on the same page, fields become editable, and Save/Cancel buttons replace Edit/Delete. No navigation occurs.

**Cancel behaviour:** Cancel discards all unsaved changes by repopulating the form from the last-loaded server state -- no API call is made. The page returns to View mode. This means the user can freely experiment with edits without risk; nothing is persisted until they explicitly click Save.

#### Sticky Header
[^ toc](#table-of-contents)

Every Detail page has a sticky header below the app bar that remains visible when scrolling:

```
+-------------------------------------------------+
| Goals > Goal Title > Edit          [Save] [Cancel] |  <- sticky
|---------------------------------------------------+
|                                                   |
|  (scrollable content: status, fields, key results)|
|                                                   |
`---------------------------------------------------+
```

The header contains:
- **Breadcrumbs** -- `MudBreadcrumbs` showing page hierarchy. The root breadcrumb (e.g. "Goals") always navigates back to the List page.
- **Page title** -- entity name in View/Edit, "New [Entity]" in New mode
- **Action buttons** -- context-sensitive per mode (Edit/Delete, Save/Cancel, Create/Cancel)

#### Status-Based Field Locking
[^ toc](#table-of-contents)

Each entity's data model table (see [Data Model](#data-model)) defines which fields are Editable, Read-only, or Hidden per status. The Detail component reads the entity's current status and applies these rules in Edit mode:

- **Editable** -- rendered as an input field (`MudTextField`, `MudSelect`, etc.)
- **Read-only** -- rendered as plain text with label styling, visually consistent with editable fields
- **Hidden** -- not shown (e.g. SubmittedAt before submission)

Example for [Goal](#goal):
- **Draft status:** Title, Description, Type, Due Date, Weight, Key Result definitions are all editable
- **Active status:** Title and Type are locked (read-only). Due Date and Key Result current values remain editable.
- **Completed/Cancelled:** Everything is read-only. Edit button is disabled.

#### Key Result Input by Unit Type
[^ toc](#table-of-contents)

The [Key Result](#key-result) `Unit` field determines how CurrentValue and TargetValue are rendered in the UI:

| Unit | Input Type | Display | Notes |
|------|-----------|---------|-------|
| **Percentage** | `MudNumericField` with "%" suffix | `75%` | Range 0-100 |
| **Number** | `MudNumericField` | `42` | No prefix/suffix |
| **Currency** | `MudNumericField` with "R" prefix | `R 150,000` | South African Rand |
| **Boolean** | `MudCheckbox` | Done / Not Done | TargetValue is always 1. CurrentValue is 0 or 1. Progress is 0% or 100%. |

#### Back Navigation
[^ toc](#table-of-contents)

All sub-pages use `MudBreadcrumbs` for consistent navigation:

| Page | Breadcrumbs |
|------|------------|
| Goal List | `Goals` (current, not clickable) |
| Goal View | `Goals` -> `Goal Title` |
| Goal Edit | `Goals` -> `Goal Title` -> `Edit` |
| New Goal | `Goals` -> `New Goal` |

Clickable breadcrumbs navigate using Blazor's router (SPA navigation, no full page reload).

## WhatsApp Channel Design
[^ toc](#table-of-contents)

> **Summary**
>
> This section describes how the 80% of the workforce who are blue collar employees interact with the system entirely through WhatsApp on their phones. Employees are identified by their phone number (linked to their Sage record), and sensitive actions require a 4-digit PIN. The system guides them through step-by-step conversations using menus, buttons, and text prompts -- no app download or web browser needed.

### Authentication
[^ toc](#table-of-contents)

Blue collar employees are identified by their phone number, which is linked to their Sage employee record. On first interaction:

1. Employee sends a message to the PMS WhatsApp Business number
2. System looks up the phone number against Employee.PhoneNumber
3. If found, the employee is authenticated and a session starts
4. If not found, the system replies asking them to contact HR

No passwords required. The phone number is the identity.

**First interaction flow:**

```mermaid
sequenceDiagram
    participant E as 👷 Employee
    participant W as 📱 WhatsApp API
    participant S as 🖥️ PMS Server
    participant DB as 🗄️ PostgreSQL

    E->>W: Sends any message
    W->>S: Webhook (phone number)
    S->>DB: Lookup Employee by PhoneNumber

    alt Phone number found (first time)
        DB-->>S: Employee record
        S->>W: "Welcome! Please set a 4-digit PIN"
        W->>E: PIN prompt
        E->>W: Enters PIN
        W->>S: PIN received
        S->>DB: Store hashed PIN
        S->>W: "PIN set! Here's your menu"
        W->>E: Main menu (list message)
    else Phone number found (returning user)
        DB-->>S: Employee record
        S->>W: Main menu
        W->>E: Main menu (list message)
    else Phone number not found
        DB-->>S: No match
        S->>W: "Phone not registered -- contact HR"
        W->>E: Error message
    end
```

Summary:
1. Employee sends any message to the PMS WhatsApp number
2. System looks up phone number -> if found, prompts employee to set a 4-digit PIN
3. Employee sets PIN -> confirmation message -> main menu
4. If not found, system replies asking them to contact HR

**Security model:** Authentication relies on WhatsApp's sender identity guarantee -- the Cloud API verifies the sender's phone number at the platform level. For sensitive actions (review submission, PIP acknowledgment, rating changes), the system requires the 4-digit PIN. The PIN can be reset by HR Admin. This mitigates SIM-swap and shared-device risks common in blue collar environments.

### Conversation Flows
[^ toc](#table-of-contents)

Every PMS action that an employee can take maps to a WhatsApp conversation flow. Flows are multi-step interactions using WhatsApp's interactive message types:

- **Interactive Buttons** (up to 3 options) -- for quick choices like ratings, approve/reject
- **List Messages** (up to 10 items) -- for menus, goal lists, review navigation
- **Free Text** -- for comments, descriptions, feedback content
- **Template Messages** -- for proactive notifications (review reminders, deadlines)

Example flows:
- **Main Menu:** List message with options: My Goals, My Reviews, Give Feedback, My PIP, Help
- **Update Goal Progress:** Select goal (list) -> Enter new progress % (text) -> Confirm (buttons)
- **Submit Self-Assessment:** Per-question flow: show question -> capture rating (buttons) -> capture comment (text) -> next question -> final confirm
- **Give Feedback:** Select recipient (list/search) -> Choose type: Praise/Constructive (buttons) -> Write content (text) -> Choose visibility (buttons) -> Confirm

### Conversation Engine
[^ toc](#table-of-contents)

The `PMS.WhatsApp` project contains:

- **Flow Definitions:** Each PMS action defined as a sequence of steps with message templates and input handlers
- **Session Manager:** Tracks where each user is in their current flow, handles timeout/expiry
- **WhatsApp API Client:** Sends/receives messages via WhatsApp Cloud API
- **Webhook Handler:** Receives inbound messages, routes to the correct flow/session
- **Message Builder:** Constructs WhatsApp interactive message payloads from flow step definitions

## Sage Integration
[^ toc](#table-of-contents)

> **Summary**
>
> The Data Sync page provides two distinct features: **PMS Bulk Edit** for day-to-day management of PMS-owned employee fields, and **Sage Import** for syncing employee/department data from the Sage HR system. PMS Bulk Edit is the primary workflow today (seed data has no Sage IDs); Sage Import is reserved for when a real Sage system is connected.

### Sync Architecture
[^ toc](#table-of-contents)

The sync system uses two separate provider abstractions for two distinct use cases:

1. **PMS Bulk Edit** -- `IBulkEditDataProvider` / `ExcelBulkEditProvider`: matches employees by internal PMS `Id`, only updates PMS-owned fields (Role, PhoneNumber, PreferredChannel). No deactivation logic. This is the primary workflow.
2. **Sage Import** -- `ISyncDataProvider` / `ExcelSyncProvider` (MVP) / `SageSyncProvider` (future): matches by `SageEmployeeId` / `SageDepartmentId`, syncs all Sage-owned fields, includes deactivation logic for employees missing from source. Reserved for future Sage integration.

The upload endpoint auto-detects which path to use: files with an `Id` column route to PMS Bulk Edit; files with a `SageEmployeeId` column route to Sage Import.

```mermaid
flowchart LR
    subgraph BulkEdit["PMS Bulk Edit"]
        EXPORT["Export from PMS<br/><i>Id + editable fields</i>"]
        EDIT["Edit in Excel<br/><i>Role, Phone, Channel</i>"]
        IMPORT_BE["Upload modified file"]
        EXPORT --> EDIT --> IMPORT_BE
        IMPORT_BE --> ENGINE_BE["Bulk Edit Engine<br/><i>match by Id, update PMS fields only</i>"]
    end

    subgraph SageImport["Sage Import (future)"]
        EXCEL["ExcelSyncProvider<br/><i>MVP -- .xlsx upload</i>"]
        SAGE["SageSyncProvider<br/><i>Future -- Sage API</i>"]
        EXCEL --> DTO["SyncEmployee[]<br/>SyncDepartment[]"]
        SAGE --> DTO
        DTO --> ENGINE["Sync Engine<br/><i>match by SageId, create, update, deactivate</i>"]
    end
```

### PMS Bulk Edit
[^ toc](#table-of-contents)

The primary day-to-day workflow for HR Admin to manage PMS-owned employee fields in bulk:

1. **Export** (`GET /api/v1/sync/export`) -- downloads an Excel file with all employees. Columns:
   - **Id** (key column, do not modify) -- internal PMS identifier used to match on re-import
   - **Read-only reference columns** (grey background, ignored on import): FirstName, LastName, Email, Title, JobLevel, Department, Manager, HireDate
   - **Editable columns**: Role, PhoneNumber, PreferredChannel
2. **Edit** -- HR Admin modifies the editable columns in Excel. Read-only columns are present for human context only.
3. **Upload** -- HR Admin uploads the modified file. The system detects the `Id` column and routes to the Bulk Edit path.
4. **Preview** -- shows which employees will be updated and what fields changed. No deactivation warnings (Bulk Edit never deactivates).
5. **Confirm** -- applies changes. Only Role, PhoneNumber, and PreferredChannel are written; all other columns are ignored.

Seed data employees are PMS-native (no Sage IDs), so PMS Bulk Edit is the correct workflow from day one.

### Sage Import
[^ toc](#table-of-contents)

Reserved for future use when a real Sage HR system is connected. This is shown as a collapsed secondary section on the Data Sync page.

- HR Admin uploads a Sage export Excel file (or future: automated via Sage API)
- Expected sheets: **Employees**, **Departments** -- column headers map to Sage-synced fields
- Matches by `SageEmployeeId` / `SageDepartmentId`
- Creates new employees/departments, updates changed records, **deactivates employees missing from the source** (correct for a full Sage extract)
- Validation: required columns checked, data types verified, duplicate SageIds flagged -- errors returned before sync proceeds

### Sync Strategy
[^ toc](#table-of-contents)

- **Scheduled sync:** Runs on a configurable schedule (e.g. nightly) via the `SageSyncJob` Hangfire recurring job (see [Background Job Engine](#background-job-engine)) -- applies to Sage Import only
- **On-demand sync:** HR Admin can trigger from the web UI. PMS Bulk Edit: export-edit-upload cycle. Sage Import: upload triggers sync.
- **PMS Bulk Edit direction:** Round-trip (PMS -> Excel -> PMS) for PMS-owned fields only
- **Sage Import direction:** One-way, Sage -> PMS (Sage is source of truth for Sage-owned fields)

### Sync Process
[^ toc](#table-of-contents)

#### PMS Bulk Edit Flow
[^ toc](#table-of-contents)

```mermaid
flowchart TD
    START["Upload modified<br/>PMS export file"] --> DETECT{"Id column<br/>present?"}
    DETECT -->|Yes| MATCH["Match by<br/>internal Id"]
    MATCH --> FOUND{"Employee<br/>found?"}
    FOUND -->|Yes| CHANGED{"PMS fields<br/>changed?"}
    FOUND -->|No| ERROR["Log error --<br/>Id not found"]
    CHANGED -->|Yes| UPDATE["Update Role,<br/>Phone, Channel"]
    CHANGED -->|No| SKIP["Skip -- no changes"]
    UPDATE --> LOG["Log results"]
    SKIP --> LOG
    ERROR --> LOG
```

#### Sage Import Flow
[^ toc](#table-of-contents)

```mermaid
flowchart TD
    START["Sage sync triggered<br/><i>scheduled or on-demand</i>"] --> FETCH["Fetch data from<br/>ISyncDataProvider"]
    FETCH --> MATCH{"Match by<br/>SageId?"}

    MATCH -->|New| CREATE["Create new<br/>Employee/Department"]
    MATCH -->|Existing| CHANGED{"Data<br/>changed?"}
    MATCH -->|Missing from source| INACTIVE["Mark Employee<br/>as Inactive"]

    CHANGED -->|Yes| UPDATE["Update record<br/>from source"]
    CHANGED -->|No| SKIP["Skip -- no changes"]

    CREATE --> LOG["Log results to SageSync"]
    UPDATE --> LOG
    INACTIVE --> LOG
    SKIP --> LOG

    LOG --> NOTIFY{"Errors or<br/>manager changes?"}
    NOTIFY -->|Yes| ALERT["Notify HR Admin"]
    NOTIFY -->|No| DONE["Sync complete"]
    ALERT --> DONE
```

1. Fetch data from the active `ISyncDataProvider`
2. Match by `SageEmployeeId` / `SageDepartmentId`
3. Create new records for unmatched IDs
4. Update existing records where source data has changed
5. Mark employees as Inactive if no longer in source
6. Log results to SageSync record

#### Conflict Resolution
[^ toc](#table-of-contents)

Manager reassignment during an active review cycle:
- **In-progress reviews keep the original manager** as reviewer -- the review was started under that relationship
- A new Review record is NOT auto-created for the new manager mid-cycle
- The next review cycle will use the updated manager from Sage
- HR Admin is notified of manager changes that affect in-progress reviews via a sync change report

Department changes during an active cycle:
- Reviews and goals remain under the original department for the current cycle
- Analytics reflect the department at the time of the review, not the current department
- `SageSync` logs all org structure changes for HR Admin review

### Synced Fields (Sage-Owned, Read-Only in PMS)
[^ toc](#table-of-contents)

These fields come from Sage and are only modified via Sage Import (not PMS Bulk Edit):
- Employee: Name, Email, Title, JobLevel, ManagerId, DepartmentId, HireDate
- Department: Name, ParentDepartmentId, HeadId

### PMS-Owned Fields (Editable via Bulk Edit)
[^ toc](#table-of-contents)

These fields are managed within PMS and can be edited via PMS Bulk Edit:
- Employee: Role (PMS role flags), PhoneNumber, PreferredChannel, WhatsApp PIN
- All performance data (goals, reviews, feedback, competencies, PIPs)

### Data Retention
[^ toc](#table-of-contents)

- Employees marked Inactive retain all performance data (legal requirement)
- Soft-delete: Entities use `IsDeleted` + `DeletedAt` fields rather than hard deletes
- HR Admin can archive employees after a configurable retention period (default: 7 years)
- Archived data is read-only but remains queryable for compliance

## Analytics & Reporting (Phase 5)
[^ toc](#table-of-contents)

> **Summary**
>
> This module gives HR and executives the dashboards and insights they need to understand performance across the organisation. It includes goal completion rates, review progress, rating distributions for calibration, feedback activity trends, competency gap analysis, PIP outcomes, and channel adoption metrics. HR sees full detail; executives see aggregate summaries by department.

Reads across all modules. Key dashboards:

- **Goal Completion Rates** -- by department, team, individual
- **Review Cycle Progress** -- completion %, overdue reviews
- **Rating Distribution** -- across org, by department, by manager (for calibration)
- **Feedback Activity** -- volume, sentiment trends, participation rates
- **Competency Gaps** -- actual vs. expected levels, by role/department
- **PIP Outcomes** -- success rates, average duration
- **Channel Usage** -- web vs. WhatsApp adoption, engagement metrics

Available to HR Admin (full detail) and Executives (aggregate/department level).

## Phased Delivery
[^ toc](#table-of-contents)

```mermaid
gantt
    title PMS Phased Delivery
    dateFormat YYYY-MM-DD
    axisFormat %b %d

    section Phase 1
    Foundation + Auth + Excel Sync  :p1a, 2026-03-23, 7d
    Goals & OKRs + WhatsApp Menu    :p1b, after p1a, 7d

    section Phase 2
    Performance Reviews             :p2, after p1b, 7d

    section Phase 3
    Continuous Feedback + 360       :p3, after p2, 7d

    section Phase 4
    Competencies + PIPs             :p4, after p3, 7d

    section Phase 5
    Analytics & Reporting           :p5, after p4, 7d
```

| Phase | Timeline | Modules | Key Deliverables |
|-------|----------|---------|-----------------|
| 1 | Week 1-2 | Foundation + Goals & OKRs | Auth, Excel sync (via `ISyncDataProvider`), org structure, employee directory, goal CRUD, key results, WhatsApp main menu + goal flows, Hangfire job engine + initial jobs (sync, notifications, goal reminders) |
| 2 | Week 3 | Performance Reviews | Review cycles, configurable perspectives, review submission (web + WhatsApp), question management |
| 3 | Week 4 | Continuous Feedback + 360 | Spontaneous feedback, feedback requests, 360 review integration, WhatsApp feedback flows |
| 4 | Week 5 | Competencies + PIPs | Competency framework CRUD, assessments, PIP lifecycle, PIP check-ins |
| 5 | Week 6 | Analytics & Reporting | Dashboards, charts, export, org-wide insights |

Each phase delivers both the web UI and WhatsApp conversation flows for the module.

## API Versioning & OpenAPI
[^ toc](#table-of-contents)

> **Summary**
>
> This is the documented contract for how all parts of the system talk to each other. It provides a single, versioned specification that describes every available operation -- like a menu of everything the system can do. The web app, WhatsApp channel, and AI tools all use this same contract, which means new features or integrations can be added without breaking existing functionality.

The API uses URL-based versioning (`/api/v1/goals`, `/api/v1/reviews`, etc.). Both the Blazor web client and WhatsApp webhook handler target a specific API version. This allows non-breaking evolution as modules are added during phased delivery.

### OpenAPI Documentation
[^ toc](#table-of-contents)

All endpoints are documented via **Swashbuckle** (Swagger) with the following conventions:

- **Swagger UI** available at `/swagger` in development -- interactive API explorer for testing
- **OpenAPI spec** (`swagger.json`) generated per API version -- single source of truth for the API contract
- **Client generation:** Blazor WASM client uses **NSwag** to auto-generate a typed HTTP client from the OpenAPI spec, eliminating manual DTO duplication and ensuring compile-time contract safety
- **Endpoint documentation:** Each controller action includes summary, parameter descriptions, response codes, and example payloads via XML doc comments and Swashbuckle annotations
- **Auth annotations:** Endpoints document their authorization requirements (anonymous, authenticated, role-specific) in the spec
- **Grouped by module:** Endpoints are tagged by domain area (Goals, Reviews, Feedback, PIPs, Competencies, Admin, WhatsApp) for organized navigation
- **Enum serialization:** All enums are serialized as strings across the API boundary using `JsonStringEnumConverter`. Clients receive human-readable values like `"Active"` and `"Percentage"` rather than integer ordinals. This prevents brittle coupling to enum ordering and makes API responses self-documenting.

## MCP Server (AI Tool Access)
[^ toc](#table-of-contents)

> **Summary**
>
> This lets AI assistants like Claude interact with the performance management system on behalf of users. For example, a manager could ask Claude "How is my team doing this quarter?" and get a real answer pulled directly from PMS data. The AI follows the same security rules as every other channel -- it can only see what the logged-in user is allowed to see.

The PMS exposes an **MCP (Model Context Protocol) server** so AI tools like Claude, custom agents, and other MCP-compatible clients can interact with the system programmatically. The MCP server calls the same Application layer use cases as the web and WhatsApp channels -- no separate business logic.

### Transport
[^ toc](#table-of-contents)

- **SSE (Server-Sent Events)** for remote clients (Claude Desktop, web-based agents)
- **stdio** for local development and CLI-based agents

### Exposed Tools
[^ toc](#table-of-contents)

AI tools can perform actions on behalf of an authenticated user:

| Tool | Description | Example Prompt |
|------|-------------|----------------|
| `list-my-goals` | List goals for the current user or a direct report | "What are my active goals?" |
| `update-goal-progress` | Update progress on a goal or key result | "Update Project X to 75%" |
| `list-pending-reviews` | Show reviews awaiting completion | "Do I have any outstanding reviews?" |
| `submit-feedback` | Give feedback to a colleague | "Send praise to Sarah for the launch" |
| `get-team-summary` | Manager view of team performance | "How is my team doing this quarter?" |
| `list-notifications` | Show pending/recent notifications | "What do I need to act on?" |
| `get-review-cycle-status` | HR Admin view of cycle progress | "What % of reviews are submitted?" |
| `get-pip-status` | Check PIP progress for a direct report | "How is John's PIP going?" |

### Exposed Resources
[^ toc](#table-of-contents)

Read-only context that AI tools can pull into their context window:

| Resource | Description |
|----------|-------------|
| `pms://employee/{id}/profile` | Employee profile and role information |
| `pms://employee/{id}/goals` | Current goals and key results with progress |
| `pms://employee/{id}/reviews` | Review history and ratings |
| `pms://employee/{id}/feedback` | Feedback received (respecting visibility rules) |
| `pms://department/{id}/summary` | Department performance overview |
| `pms://review-cycle/{id}/status` | Cycle progress and completion stats |

### Authorization
[^ toc](#table-of-contents)

- MCP tools enforce the **same role-based access control** as the web and WhatsApp channels -- a manager can only see their direct reports, HR sees all, etc.
- Authentication is handled via OAuth token passed in the MCP connection -- the MCP server resolves the token to an Employee and applies their Role permissions
- All MCP actions are logged to the AuditLog with `Channel = MCP`

### Implementation
[^ toc](#table-of-contents)

- Built as a standalone .NET project (`PMS.McpServer`) in the solution
- Calls the Web API via HTTP through the OpenAPI layer -- same entry point as all other clients, benefiting from the same validation, auth middleware, and rate limiting
- Uses the **C# MCP SDK** (`ModelContextProtocol` NuGet package)
- Uses the **NSwag-generated HTTP client** (same one the Blazor app uses) to call the API -- stays in sync with the OpenAPI contract automatically
- Tool definitions are auto-documented with descriptions and parameter schemas so AI tools can discover capabilities via `tools/list`

## Roadmap Parking Lot
[^ toc](#table-of-contents)

> **Summary**
>
> These are features and capabilities that are designed or partially designed but deliberately excluded from the MVP phases. They exist here so they are not forgotten -- the data model may already include fields to support them, but no UI, business logic, or API endpoints will be built until these are prioritised. Each item includes enough context to pick up later without re-designing from scratch.

### Goal Cascading
[^ toc](#table-of-contents)

**What:** Allow goals to form a hierarchy -- organisation-wide goals break down into department goals, which break down into team goals, which break down into individual goals. A manager creates a strategic goal and employees create sub-goals that "roll up" to it.

**Data model support:** `Goal.ParentGoalId` (FK -> Goal, nullable) and `Goal.Type` [Individual, Team, Organization] already exist in the schema. The relationship `Goal }o--o| Goal : "ParentGoalId"` is in the ER diagram.

**What's NOT built:**
- No UI for selecting a parent goal when creating/editing goals
- No tree/hierarchy visualisation of cascaded goals
- No progress rollup from child goals to parent goals
- No validation rules around cascading (e.g. can an Individual goal be a child of another Individual goal?)
- Goal.Type is always "Individual" in MVP -- Team and Organization types have no distinct behaviour yet

**Open design questions for later:**
- Does progress roll up automatically (like Key Results -> Goal), or is it alignment tracking only?
- Who creates the link -- employee picks parent, or manager assigns top-down?
- How deep can the hierarchy go? (org -> dept -> team -> individual = 4 levels?)
- Should child goals inherit period/due date constraints from the parent?

### Department Hierarchy Navigation
[^ toc](#table-of-contents)

**What:** Render the department structure as a navigable tree, allowing HR Admins and Executives to drill down from the top of the org to individual departments and see nested sub-departments.

**Data model support:** `Department.ParentDepartmentId` (FK -> Department, nullable) already exists and is synced from Sage.

**What's NOT built:**
- No tree/org-chart UI component for browsing department hierarchy
- No drill-down navigation from parent department to child departments
- Department List page shows a flat list in MVP

**Open design questions for later:**
- Tree view vs. org chart visualisation vs. collapsible list?
- Should department-scoped views (reviews, analytics) include sub-departments by default?

### Goal Period Filtering
[^ toc](#table-of-contents)

**What:** Allow goals to be tagged with a performance period (e.g. "Q1 2026", "FY 2026") so that dashboards and reports can filter and group goals by time period rather than just by due date.

**Data model support:** `Goal.PeriodStart` and `Goal.PeriodEnd` (both DateTime, nullable) already exist in the schema.

**What's NOT built:**
- No UI for setting PeriodStart/PeriodEnd when creating or editing goals
- No period picker or predefined period definitions (Q1, Q2, FY, etc.)
- No filtering or grouping by period in goal lists or analytics
- `DueDate` is the only time-related field exposed in MVP

**Open design questions for later:**
- Are periods set manually per goal, or derived from a system-wide period definition (like ReviewCycle dates)?
- Should goals automatically inherit the period of their parent goal (if Goal Cascading is implemented)?
- Is this just for reporting/filtering, or do periods enforce constraints (e.g. goals must fall within the active period)?
- Should there be an admin UI for defining named periods (Q1 2026 = Jan 1 - Mar 31)?

### Direct Sage API Integration
[^ toc](#table-of-contents)

**What:** Replace the manual Excel upload sync with a direct API connection to Sage, enabling fully automated, on-demand employee and department syncing.

**Data model support:** The `ISyncDataProvider` interface is already abstracted -- `ExcelSyncProvider` (MVP) and `SageSyncProvider` (future) are both documented in [Sync Architecture](#sync-architecture).

**What's NOT built:**
- No `SageSyncProvider` implementation
- No Sage API authentication/connection configuration UI
- No real-time or webhook-triggered sync from Sage

**Open design questions for later:**
- Which Sage API version and authentication method?
- Webhook-triggered sync (Sage pushes changes) vs. scheduled polling?
- How to handle Sage API rate limits and partial failures?

### MCP Server (AI Tool Access)
[^ toc](#table-of-contents)

**What:** An AI-facing interface that lets tools like Claude interact with PMS data on behalf of authenticated users -- querying goals, submitting feedback, checking review status via natural language.

**Data model support:** Fully designed in [MCP Server (AI Tool Access)](#mcp-server-ai-tool-access) -- tools, resources, transport, and authorisation model are documented.

**What's NOT built:**
- The entire `PMS.McpServer` project
- No MCP transport layer (SSE/stdio)
- Not assigned to any delivery phase

**Dependencies:** Requires stable API endpoints across multiple modules before it's useful. Best built after Phase 5 when all API endpoints exist.

### Learning Management System (LMS)
[^ toc](#table-of-contents)

**What:** Training content, course assignments, completion tracking, and integration with competency development plans.

**Status:** Listed in [Non-Goals](#non-goals) as "may be a future addition." No data model or design work done.

## Testing Strategy
[^ toc](#table-of-contents)

> **Summary**
>
> This describes how the development team ensures the system works correctly before it reaches users. Testing happens at three levels: individual business rules are verified in isolation, the full system is tested with a real database to confirm everything connects properly, and the web and WhatsApp interfaces are tested end-to-end to simulate real employee interactions. Realistic test data mimicking an actual org structure is used throughout.

- **Unit Tests:** Domain logic, state machine transitions, conversation flow steps
- **Integration Tests:** API endpoints, EF Core queries against test PostgreSQL, WhatsApp webhook handling
- **End-to-End:** Blazor UI tests, WhatsApp flow simulation tests
- **Test data:** Seeded with realistic org structure (departments, managers, reports) for development




