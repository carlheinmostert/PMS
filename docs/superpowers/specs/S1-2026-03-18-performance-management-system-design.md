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
| 2.8 | 2026-03-23 | **Navigation Properties in Entity Tables:** Added navigation properties and inverse collection rows to all 20 entity attribute tables in [Data Model](#data-model). Each entity table now shows resolved FK navigations (e.g., Employee from EmployeeId) and inverse collections (e.g., DirectReports as inverse of Employee.ManagerId). Covers: [Employee](#employee), [Department](#department), [SageSync](#sagesync), [AuditLog](#auditlog), [Goal](#goal), [Key Result](#key-result), [ReviewCycle](#reviewcycle), [Review](#review), [Review Question](#review-question), [Review Response](#review-response), [Peer Nomination](#peer-nomination), [Feedback](#feedback), [Feedback Request](#feedback-request), [Competency](#competency), [JobTitle](#jobtitle), [Role Competency](#role-competency), [Competency Assessment](#competency-assessment), [PIP](#pip), [PIP Goal](#pip-goal), [PIP Check-In](#pip-check-in), [Conversation Session](#conversation-session), [Message Log](#message-log), [Notification](#notification). |
| 2.9 | 2026-03-23 | **Read Only & Edit Patterns:** Added "Read Only Pattern" and "Edit Pattern" columns to all 23 entity attribute tables in [Data Model](#data-model). Defines how each field renders in view mode (field-value, EntitySelector link, MudChip, collections) and edit mode (MudTextField, MudSelect, MudDatePicker, EntitySelector search, InlineChildEditor, etc.). Sage-owned fields marked with sage-label in read mode and Read-only (Sage) in edit mode. Navigation properties show EntitySelector (link) for read and -- (via FK) for edit. Immutable system entities (AuditLog, SageSync, MessageLog, ConversationSession, Notification) use N/A for edit patterns. |
| 2.10 | 2026-03-23 | **Role-Based Access in Status Columns:** Updated all entity attribute table status columns to show role-based access using `Edit [roles] / Read-only [roles]` convention. Five roles: Employee, Manager, DeptHead, HRAdmin, Executive. Sage-owned fields are `Read-only [All]`. Employee PMS-owned fields (Role, PhoneNumber, PreferredChannel, ManagerId, DepartmentId) are `Edit [HRAdmin]`. Goal content fields are `Edit [All]` in Draft, status transitions restricted to `Edit [HRAdmin, Manager, DeptHead]`. ReviewCycle management is `Edit [HRAdmin]`. Review responses are `Edit [All]` (reviewers fill in their own). PeerNomination approval is `Edit [HRAdmin]`. Feedback is `Edit [All]`. PIP management is `Edit [HRAdmin, Manager]`. Competency definitions and role mappings are `Edit [HRAdmin]`, assessments are `Edit [Manager, DeptHead]`. System entities (AuditLog, SageSync, ConversationSession, MessageLog, Notification) are `Read-only [All]`. Entities without per-status columns (Department, SageSync, AuditLog, ReviewQuestion, ReviewResponse, Feedback, Competency, JobTitle, RoleCompetency, CompetencyAssessment, PIPCheckIn, MessageLog) gained an "Access" column for role-based access. |
| 2.11 | 2026-03-23 | **Authentication & Authorization:** Added new consolidated [Authentication & Authorization](#authentication--authorization) section between Architecture and Feature Specifications. Covers [Web Channel Authentication](#web-channel-authentication) (JWT, localStorage, claims), [WhatsApp Channel Authentication](#whatsapp-channel-authentication) (phone + PIN, PBKDF2 hashing, rate limiting), [Role Model](#role-model) (5-role flags enum with multi-role support), [Active Role Switching](#active-role-switching) (client-side role chip switching in app bar), [Field-Level Access Control](#field-level-access-control) (per-status role-based editability), [Sidebar Navigation Visibility](#sidebar-navigation-visibility), and [API Authorization](#api-authorization) (JWT bearer, data scoping, audit logging). Updated [Tech Stack](#tech-stack) auth rows to reflect current implementation (JWT bearer, no SSO yet). |
| 2.12 | 2026-03-23 | **Compact Role Access Convention:** Replaced verbose `Edit [roles] / Read-only [complement]` pattern with compact `Edit [roles]` convention across all 23 entity attribute tables. Unlisted roles are implicitly read-only. Added `Self` pseudo-role for Employee.PhoneNumber and Employee.PreferredChannel (`Edit [HRAdmin, Self]`). Updated [Field-Level Access Control](#field-level-access-control) convention description. |
| 2.13 | 2026-03-23 | **Click-to-Edit & Organogram Enhancements:** Added Pattern 5 (Click-to-Edit inline field editor) to CRUD Entity Form Standard spec -- five-state lifecycle, Tab rotation, batch save, Sage tooltip icons. Organogram updates: resizable detail panel with draggable splitter (400-800px, localStorage), pin toggle (pinned/unpinned, localStorage), Employee Organisation sentence flow with inline Click-to-Edit, progressive next-level expansion (chevron expands one level deeper each click), tooltip renames ("Expand Full Hierarchy", "Expand Next Level"). Sage tooltip convention: amber info icon replaces "Synced from Sage" text labels across all entity forms. Updated Employee entity table Organisation fields to use Click-to-Edit (inline) edit pattern. |
| 2.14 | 2026-03-24 | **Keyboard-First Editing & Navigation Conventions:** Added [Keyboard-First Editing Principle](#keyboard-first-editing-principle) sub-section under Entity Page Pattern -- Tab rotation, auto-focus, keyboard-operable date/select inputs, preserved error states. Added [Navigation Conventions](#navigation-conventions) sub-section -- post-creation highlight navigation, same-component parameter detection, forceLoad guidance. |
| 2.15 | 2026-03-25 | **WhatsApp Access on Employee Form:** Updated [Employee](#employee) entity table -- PinHash, PinFailedAttempts, PinLockedUntil fields now visible to HR Admins in a WhatsApp Access sub-section (previously hidden). PIN Status shown as MudChip, account locked status as MudChip, failed attempts as field-value. Reset PIN and Unlock action buttons for HR Admins. New API endpoints: `PUT /api/v1/employees/{id}/reset-pin`, `PUT /api/v1/employees/{id}/unlock`. |
| 2.16 | 2026-03-25 | **Global Authorization & Role-Based Access Control:** Updated [API Authorization](#api-authorization) with global `[Authorize]` filter (only AuthController has `[AllowAnonymous]`), .NET 10 JWT fix (`UseSecurityTokenValidators = true`). Added [Role-Based Data Scoping](#role-based-data-scoping) table defining per-entity visibility rules for all 5 roles (Employee/Manager/DeptHead/HRAdmin/Executive). Added [HRAdmin-Only Operations](#hradmin-only-operations) table listing restricted endpoints (sync, reset-pin, unlock, department updates). |
| 2.17 | 2026-03-26 | **Logging Standard:** Added [Logging Standard](#logging-standard) subsection under [Architecture](#architecture) -- ILogger<T> requirement, log level definitions, structured logging with named parameters, no bare catch blocks, WhatsApp 200 OK rule. |
| 2.7 | 2026-03-23 | **ERD Playground Standard Rebuild:** Rebuilt all 9 inline SVG ERDs (master overview + 8 per-section) to match the ERD playground visual standard. Added `<<sage>>` stereotype in amber (#d97706) for Sage-synced fields, `<<deferred>>` stereotype in gray (#6e7681) for parking lot fields, enum values in cyan (#67e8f9) below enum-typed fields, computed fields in purple (#a371f7). Module-coloured grouping boxes around related entities. Orthogonal connectors with UML multiplicity and role names on both ends, arrow markers at target end. Separator lines between header and field rows. Sections updated: [Foundation](#foundation-entities), [Goals & OKRs](#goals--okrs), [Performance Reviews](#performance-reviews), [Continuous Feedback](#continuous-feedback), [Competency Frameworks](#competency-frameworks), [PIPs](#performance-improvement-plans-pips), [WhatsApp](#whatsapp-channel-entities), [Notifications](#notifications). |

## Table of Contents

- [Version History](#version-history)
- [Overview](#overview)
- [Goals](#goals)
- [Non-Goals](#non-goals)
- [User Roles](#user-roles)
- [Architecture](#architecture)
  - [Tech Stack](#tech-stack)
  - [Architectural Rule: All Clients Through OpenAPI](#architectural-rule-all-clients-through-openapi)
  - [Clean Architecture](#clean-architecture)
  - [System Flow](#system-flow)
  - [Background Job Engine](#background-job-engine)
    - [Why Hangfire](#why-hangfire)
    - [Job Categories](#job-categories)
    - [Registered Jobs](#registered-jobs)
    - [Architecture](#architecture-1)
    - [Dashboard Access](#dashboard-access)
    - [Phased Introduction](#phased-introduction)
  - [Logging Standard](#logging-standard)
- [Authentication & Authorization](#authentication--authorization)
  - [Web Channel Authentication](#web-channel-authentication)
  - [WhatsApp Channel Authentication](#whatsapp-channel-authentication)
  - [Role Model](#role-model)
  - [Active Role Switching](#active-role-switching)
  - [Field-Level Access Control](#field-level-access-control)
  - [Sidebar Navigation Visibility](#sidebar-navigation-visibility)
  - [API Authorization](#api-authorization)
    - [Role-Based Data Scoping](#role-based-data-scoping)
    - [HRAdmin-Only Operations](#hradmin-only-operations)
- [Feature Specifications](#feature-specifications)
- [Data Model](#data-model)
  - [Entity Relationship Diagram](#entity-relationship-diagram)
  - [Foundation Entities](#foundation-entities)
    - [Employee](#employee)
    - [Department](#department)
    - [SageSync](#sagesync)
    - [AuditLog](#auditlog)
  - [Goals & OKRs](#goals-okrs)
    - [Goal](#goal)
    - [Key Result](#key-result)
  - [Performance Reviews](#performance-reviews)
    - [ReviewCycle](#reviewcycle)
    - [Review](#review)
    - [Review Question](#review-question)
    - [Review Response](#review-response)
    - [Peer Nomination](#peer-nomination)
    - [Review Generation](#review-generation)
    - [Calibration](#calibration)
  - [Continuous Feedback](#continuous-feedback)
    - [Feedback](#feedback)
    - [Feedback Request](#feedback-request)
  - [Competency Frameworks](#competency-frameworks)
    - [Competency](#competency)
    - [JobTitle](#jobtitle)
    - [Role Competency](#role-competency)
    - [Competency Assessment](#competency-assessment)
  - [Performance Improvement Plans (PIPs)](#performance-improvement-plans-pips)
    - [PIP](#pip)
    - [PIP Goal](#pip-goal)
    - [PIP Check-In](#pip-check-in)
  - [WhatsApp Channel Entities](#whatsapp-channel-entities)
    - [Conversation Session](#conversation-session)
    - [Message Log](#message-log)
- [Notifications](#notifications)
    - [Notification](#notification)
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
    - [Page Structure](#page-structure)
    - [Full CRUD Requirement](#full-crud-requirement)
    - [Detail Page: Three Modes](#detail-page-three-modes)
    - [Sticky Header](#sticky-header)
    - [Status-Based Field Locking](#status-based-field-locking)
    - [Key Result Input by Unit Type](#key-result-input-by-unit-type)
    - [Back Navigation](#back-navigation)
    - [Keyboard-First Editing Principle](#keyboard-first-editing-principle)
    - [Navigation Conventions](#navigation-conventions)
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
    - [PMS Bulk Edit Flow](#pms-bulk-edit-flow)
    - [Sage Import Flow](#sage-import-flow)
    - [Conflict Resolution](#conflict-resolution)
  - [Synced Fields (Sage-Owned, Read-Only in PMS)](#synced-fields-sage-owned-read-only-in-pms)
  - [PMS-Owned Fields (Editable via Bulk Edit)](#pms-owned-fields-editable-via-bulk-edit)
  - [Data Retention](#data-retention)
- [Analytics & Reporting (Phase 5)](#analytics-reporting-phase-5)
- [Phased Delivery](#phased-delivery)
- [API Versioning & OpenAPI](#api-versioning-openapi)
  - [OpenAPI Documentation](#openapi-documentation)
- [MCP Server (AI Tool Access)](#mcp-server-ai-tool-access)
  - [Transport](#transport)
  - [Exposed Tools](#exposed-tools)
  - [Exposed Resources](#exposed-resources)
  - [Authorization](#authorization)
  - [Implementation](#implementation)
- [Roadmap Parking Lot](#roadmap-parking-lot)
  - [Goal Cascading](#goal-cascading)
  - [Department Hierarchy Navigation](#department-hierarchy-navigation)
  - [Goal Period Filtering](#goal-period-filtering)
  - [Direct Sage API Integration](#direct-sage-api-integration)
  - [MCP Server (AI Tool Access)](#mcp-server-ai-tool-access-1)
  - [Learning Management System (LMS)](#learning-management-system-lms)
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
| Auth (Web) | JWT Bearer (email + password) | Token-based auth, SSO planned for future |
| Auth (WhatsApp) | Phone number + 4-digit PIN | Linked to Sage employee record |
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

### Logging Standard
[^ toc](#table-of-contents)

All code uses `ILogger<T>` via dependency injection. No `Console.WriteLine`, no `Debug.Write`.

**No bare catch blocks** -- every `catch` must log with `_logger.LogError(ex, "context")`.

**Log levels:**

| Level | Use |
|-------|-----|
| LogInformation | Flow events, key operations (user login, goal created, sync started, WhatsApp message received) |
| LogWarning | Recoverable issues (employee not found, invalid input, PIN lockout, FK resolution failure) |
| LogError | Unhandled exceptions, API call failures, database errors |

**Structured logging with named parameters:**

    _logger.LogInformation("Processing {FlowId} for {EmployeeId}", flowId, empId);

Do not use string interpolation -- use named placeholders so log aggregators can index them.

**Context:** Always include relevant IDs (employee, goal, session, flow) in log messages.

**WhatsApp webhook:** Must always return 200 OK even on errors, but errors MUST be logged.

## Authentication & Authorization
[^ toc](#table-of-contents)

> **Summary**
>
> This section consolidates all authentication and authorization rules across channels. It covers how users prove their identity (web login, WhatsApp PIN), what roles exist, how multi-role users switch between roles in the UI, what each role can see and edit, and how the API enforces access control.

### Web Channel Authentication
[^ toc](#table-of-contents)

- Login with email and password. On success, the API issues a JWT token.
- Token stored in `localStorage` on the client. Attached to all API requests via `AuthDelegatingHandler`.
- JWT claims include: `nameidentifier` (employeeId as Guid), `emailaddress` (string), `role_flags` (integer representation of flags enum).
- Token lifetime is configured in API settings (`JwtSettings` section).
- No SSO yet -- email-only login for MVP. SSO (SAML/OAuth) planned for a future phase.

### WhatsApp Channel Authentication
[^ toc](#table-of-contents)

- Employees are identified by their phone number, which is linked to their Sage employee record via `Employee.PhoneNumber`.
- On first interaction, the system prompts the employee to set a 4-digit PIN.
- PIN is hashed with PBKDF2 and stored in `Employee.PinHash`. Never stored in plain text.
- Authentication relies on WhatsApp's sender identity guarantee -- the Cloud API verifies the sender's phone number at the platform level.
- For sensitive actions (review submission, PIP acknowledgment, rating changes), the system requires the 4-digit PIN.
- Rate limiting: 3 failed PIN attempts = 15 minute lockout (tracked in `Employee.PinFailedAttempts` and `Employee.PinLockedUntil`).
- PIN can be reset by HR Admin.

### Role Model
[^ toc](#table-of-contents)

Five roles defined as a `[Flags]` enum:

| Flag | Value | Description |
|------|-------|-------------|
| Employee | 1 | Own goals, reviews, feedback, competencies |
| Manager | 2 | Everything for direct reports + own data |
| DepartmentHead | 4 | Everything for their department |
| HRAdmin | 8 | Full system access, configuration, all employee data |
| Executive | 16 | Org-wide analytics and dashboards, read-only |

- Users can hold multiple roles simultaneously (e.g., Employee + Manager + DeptHead). The flags enum supports this via bitwise OR.
- Department Head status is derived from `Department.HeadId`, not from `Employee.Role`. A Manager who is also a Department Head gets both permission scopes.
- Roles are synced from Sage via the PMS Bulk Edit import or assigned by HR Admin directly in PMS.
- Role hierarchy for UI visibility: Employee < Manager < DeptHead < HRAdmin. Executive is a separate track (read-only analytics, not part of the management chain).

### Active Role Switching
[^ toc](#table-of-contents)

Users with multiple roles can switch their active role in the app bar without logging out or changing their JWT:

- Role chips are displayed next to the user's name in the app bar. The active role chip is filled/highlighted; inactive role chips are outlined/dimmed.
- Clicking a chip switches to that role -- the UI re-renders with that role's permissions applied.
- Clicking the already-active chip deactivates role filtering (all roles active again, which is the default).
- When a single role is active, an "Acting as:" label appears before the chips.
- Does NOT change the JWT -- purely a client-side filter on which role's permissions apply to UI visibility and field access.
- On login, all roles are active by default (no filtering).
- The active role is stored in the `AuthService` (client-side, not persisted across sessions).
- Use cases: HR Admins testing what employees see, managers reviewing department head views, verifying role-based field access.

### Field-Level Access Control
[^ toc](#table-of-contents)

- Every entity attribute has role-based access defined per status (see entity attribute tables in [Data Model](#data-model)).
- Convention: `Edit [roles]` in status columns -- unlisted roles are implicitly read-only. `Read-only [All]` means fully locked. `Edit [All]` means everyone can edit. `Self` pseudo-role = employee viewing own profile.
- Sage-owned fields: `Read-only [All]` for everyone except HR Admin (who sees an override warning via the Sage label pattern defined in [CRUD Entity Form Standard](2026-03-22-crud-entity-form-standard.md)).
- The four relationship editing patterns (EntitySelector, InlineChildEditor, RelatedCollection, LinkableCollection) defined in the [CRUD Entity Form Standard](2026-03-22-crud-entity-form-standard.md) all respect role-based access.

### Sidebar Navigation Visibility
[^ toc](#table-of-contents)

Navigation items are shown or hidden based on the user's active role. Full sidebar structure is defined in [Role-Based UI Adaptation](#role-based-ui-adaptation). Summary:

| Group | Visible To |
|-------|-----------|
| Dashboard | All |
| Organisation (Directory, Departments) | Manager, DeptHead, HRAdmin, Executive |
| Goals | All |
| Administration (Data Sync) | HRAdmin only |

When active role switching is engaged, sidebar items filter to match the selected role.

### API Authorization
[^ toc](#table-of-contents)

- **Global `[Authorize]` filter** -- all API controllers require JWT authentication by default. Only `AuthController` (login endpoint) is decorated with `[AllowAnonymous]`.
- The API validates the JWT signature, expiration, and issuer on every request. Unauthenticated requests receive HTTP 401.
- **.NET 10 JWT compatibility** -- `UseSecurityTokenValidators = true` is set on `JwtBearerOptions` to use the legacy `ISecurityTokenValidator` path, which is required for correct JWT validation in .NET 10.

#### Role-Based Data Scoping
[^ toc](#table-of-contents)

All list endpoints apply role-based filtering to restrict the data returned:

| Entity | Employee | Manager | DeptHead | HRAdmin / Executive |
|--------|----------|---------|----------|---------------------|
| Goals | Own goals only | Own + direct reports | Department goals | All |
| Employees | Own profile only | Own + direct reports | Department employees | All |
| Departments | Can view all (needed for navigation) | Can view all | Can view all | Can view all |
| Organogram | Can view (scope filtering already applied) | Can view | Can view | Can view |
| Sync summary | Can view | Can view | Can view | Can view |

#### HRAdmin-Only Operations
[^ toc](#table-of-contents)

The following operations return HTTP 403 for non-HRAdmin users:

| Endpoint | Operation |
|----------|-----------|
| `PUT /api/v1/employees/{id}/reset-pin` | Reset WhatsApp PIN |
| `PUT /api/v1/employees/{id}/unlock` | Unlock PIN-locked account |
| `PUT /api/v1/departments/{id}` | Update department head |
| `GET /api/v1/sync/export` | Export Excel |
| `POST /api/v1/sync/preview` | Preview import changes |
| `POST /api/v1/sync/upload` | Apply import |
| `GET /api/v1/sync/history` | View sync history |

- Field-level filtering: the API respects role for sensitive operations (e.g., only HR Admin can update `Employee.ManagerId`, `Employee.DepartmentId`, `Employee.Role`).
- All API actions are logged to `AuditLog` with the appropriate channel (Web, WhatsApp, MCP, System).
- MCP channel uses the same JWT-based auth -- see [MCP Server Authorization](#authorization) for details.

## Feature Specifications
[^ toc](#table-of-contents)

Detailed feature designs are maintained as separate specification documents linked below. Each feature spec contains full architecture, data flow, interactions, and implementation details.

| Feature | Spec Document | Summary | Phase |
|---------|--------------|---------|-------|
| Organogram | [Organogram Design Spec](2026-03-21-organogram-design.md) | Interactive org chart with combined department/employee hierarchy view, semantic zoom, d3-org-chart via JS interop, role-based access, context menus, search, and HR Admin drag-and-drop management | Phase 1+ |
| CRUD Entity Form Standard | [Spec](2026-03-22-crud-entity-form-standard.md) | Standardised patterns for entity CRUD forms: relationship editing (EntitySelector, InlineChildEditor, RelatedCollection), compact form styling, and all form-related conventions | All Phases |
### UI Theme

The Blazor web app uses a custom MudBlazor theme applied globally via `MudThemeProvider` in `App.razor`:

- **Secondary color:** Blue Grey 500 (`#607D8B`) — chosen for subtle, professional label styling
- **Attribute labels** use `Typo.caption` with `Color.Secondary` followed by a colon (e.g., "First Name:"), giving a consistent, understated look across detail views and forms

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

![Master Entity Relationship Diagram](images/master-erd.png)

> For an interactive version with field details, filtering, and click-to-inspect, open the [ERD Playground](../../pms-erd.html).

> **Convention:** In the per-section diagrams below, stub entities (shown without fields) represent references to entities defined in other modules. Full field details appear only in the entity's home section.

### Foundation Entities
[^ toc](#table-of-contents)

> **Summary**
>
> These are the core people and organisation records: employees, departments, sync history from Sage, and the audit trail that tracks every change. This is the foundation that all other modules -- goals, reviews, feedback -- are built upon.

All entities inherit `CreatedAt`, `UpdatedAt`, `IsDeleted` (bool), and `DeletedAt` (DateTime, nullable) from a `BaseEntity` class. Soft-delete is used across all entities -- hard deletes are not performed. EF Core global query filters exclude soft-deleted records by default.

![Foundation Entities ERD](images/foundation-erd.png)

#### Employee
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Active | Inactive | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|----------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | Read-only [All] | field-value | N/A | |
| SageEmployeeId | string | Yes | -- | Read-only [All] | Read-only [All] | field-value + sage-label | Read-only (Sage) | Synced from Sage, maps to Sage record |
| Email | string | Yes | -- | Read-only [All] | Read-only [All] | field-value + sage-label | Read-only (Sage) | Synced from Sage |
| FirstName | string | Yes | -- | Read-only [All] | Read-only [All] | field-value + sage-label | Read-only (Sage) | Synced from Sage |
| LastName | string | Yes | -- | Read-only [All] | Read-only [All] | field-value + sage-label | Read-only (Sage) | Synced from Sage |
| Title | string | No | -- | Read-only [All] | Read-only [All] | field-value + sage-label | Read-only (Sage) | Synced from Sage, mapped to [JobTitle](#competency-frameworks) during sync |
| JobLevel | string | No | -- | Read-only [All] | Read-only [All] | field-value + sage-label | Read-only (Sage) | Synced from Sage |
| ManagerId | FK -> Employee | No | -- | Edit [HRAdmin] | Read-only [All] | EntitySelector (link) + sage-label | Click-to-Edit (inline, HR Admin override) | Synced from Sage, self-referencing |
| DepartmentId | FK -> [Department](#department) | Yes | -- | Edit [HRAdmin] | Read-only [All] | EntitySelector (link) + sage-label | Click-to-Edit (inline, HR Admin override) | Synced from Sage |
| JobTitleId | FK -> [JobTitle](#competency-frameworks) | No | null | Edit [HRAdmin] | Read-only [All] | EntitySelector (link) | EntitySelector (search + preview) | Mapped from Title during sync, links to competency framework |
| Role | [Employee, Manager, DepartmentHead, HRAdmin, Executive] | Yes | Employee | Edit [HRAdmin] | Read-only [All] | MudChip | Click-to-Edit (inline, MudChipSet multi-select) | Flags enum -- supports multiple roles |
| PhoneNumber | string | No | -- | Edit [HRAdmin, Self] | Read-only [All] | field-value | Click-to-Edit (inline, MudTextField) | Self = own profile. Used for WhatsApp channel identification |
| PinHash | string | No | null | Edit [HRAdmin] | Read-only [All] | MudChip (PIN Status: Set/Not Set, HRAdmin only) | Reset PIN action button (HRAdmin only) | Hashed 4-digit PIN for WhatsApp auth. Never stored in plain text. Shown as status chip in WhatsApp Access sub-section |
| PinFailedAttempts | int | Yes | 0 | Edit [HRAdmin] | Read-only [All] | field-value (HRAdmin only) | Reset via Reset PIN / Unlock actions | Tracks consecutive failed PIN attempts. Shown in WhatsApp Access sub-section |
| PinLockedUntil | DateTime | No | null | Edit [HRAdmin] | Read-only [All] | MudChip (Locked/Unlocked, HRAdmin only) | Unlock action button (HRAdmin only) | Set to 15 minutes from lockout when max attempts (3) reached. Shown in WhatsApp Access sub-section |
| PreferredChannel | [Web, WhatsApp] | Yes | Web | Edit [HRAdmin, Self] | Read-only [All] | field-value | Click-to-Edit (inline, MudSelect) | Self = own profile |
| HireDate | DateTime | No | -- | Read-only [All] | Read-only [All] | field-value + sage-label | Read-only (Sage) | Synced from Sage |
| Status | [Active, Inactive] | Yes | Active | Read-only [All] | Read-only [All] | MudChip | Read-only (Sage) | Synced from Sage |
| | | | | **Navigation Properties** | | | | |
| Department | [Department](#department)? | -- | -- | -- | -- | EntitySelector (link) | -- (via DepartmentId) | Resolved from DepartmentId |
| Manager | [Employee](#employee)? | -- | -- | -- | -- | EntitySelector (link) | -- (via ManagerId) | Resolved from ManagerId |
| DirectReports | Collection<[Employee](#employee)> | -- | -- | -- | -- | LinkableCollection (expandable list) | LinkableCollection (search + link/unlink, HR Admin) | Inverse of Employee.ManagerId |
| Goals | Collection<[Goal](#goal)> | -- | -- | -- | -- | LinkableCollection (expandable list) | LinkableCollection (search + link/unlink) | Inverse of Goal.EmployeeId |

> **Sage-sourced fields** (Email, FirstName, LastName, Title, JobLevel, ManagerId, DepartmentId, HireDate, Status) are read-only in the PMS -- they are overwritten on each sync.

#### Department
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| SageDepartmentId | string | Yes | -- | Read-only [All] | field-value + sage-label | Read-only (Sage) | Synced from Sage, maps to Sage record |
| Name | string | Yes | -- | Read-only [All] | field-value + sage-label | Read-only (Sage) | Synced from Sage |
| ParentDepartmentId | FK -> Department | No | null | Read-only [All] | EntitySelector (link) + sage-label | Read-only (Sage) | **Deferred** -- see [Department Hierarchy Navigation](#department-hierarchy-navigation). Field synced from Sage but no tree UI in MVP. |
| HeadId | FK -> [Employee](#employee) | No | null | Edit [HRAdmin, DeptHead] | EntitySelector (link) | EntitySelector (search + preview) | |
| | | | | **Navigation Properties** | | | |
| Head | [Employee](#employee)? | -- | -- | -- | EntitySelector (link) | -- (via HeadId) | Resolved from HeadId |
| ParentDepartment | [Department](#department)? | -- | -- | -- | EntitySelector (link) | -- (via ParentDepartmentId) | Resolved from ParentDepartmentId |
| Employees | Collection<[Employee](#employee)> | -- | -- | Edit [HRAdmin] | LinkableCollection (expandable list) | LinkableCollection (search + link/unlink, HR Admin) | Inverse of Employee.DepartmentId |
| ChildDepartments | Collection<[Department](#department)> | -- | -- | Read-only [All] | RelatedCollection (expandable list) | RelatedCollection (read-only) | Inverse of Department.ParentDepartmentId |

> Department records are synced from Sage. Fields are read-only in the PMS.

#### SageSync
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| SyncedAt | DateTime | Yes | Now | Read-only [All] | field-value | N/A | |
| Status | [Pending, Completed, Failed] | Yes | Pending | Read-only [All] | MudChip | N/A | String field, not enum |
| EmployeesProcessed | int | Yes | 0 | Read-only [All] | field-value | N/A | |
| DepartmentsProcessed | int | Yes | 0 | Read-only [All] | field-value | N/A | |
| EmployeesCreated | int | Yes | 0 | Read-only [All] | field-value | N/A | |
| EmployeesUpdated | int | Yes | 0 | Read-only [All] | field-value | N/A | |
| EmployeesDeactivated | int | Yes | 0 | Read-only [All] | field-value | N/A | |
| DepartmentsCreated | int | Yes | 0 | Read-only [All] | field-value | N/A | |
| DepartmentsUpdated | int | Yes | 0 | Read-only [All] | field-value | N/A | |
| Errors | JSON | No | null | Read-only [All] | field-value | N/A | Structured error log for failed records |
| TriggeredById | FK -> [Employee](#employee) | No | null | Read-only [All] | EntitySelector (link) | N/A | Employee who triggered manual sync |
| | | | | **Navigation Properties** | | | |
| TriggeredBy | [Employee](#employee)? | -- | -- | -- | EntitySelector (link) | -- (via TriggeredById) | Resolved from TriggeredById |

> Sage is the source of truth. Employee and Department records are synced on a schedule or on-demand via the `SageSyncJob` Hangfire recurring job (see [Background Job Engine](#background-job-engine)).

#### AuditLog
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| EntityType | string | Yes | -- | Read-only [All] | field-value | N/A | e.g. "Review", "PIP", "Goal" |
| EntityId | Guid | Yes | -- | Read-only [All] | field-value | N/A | |
| Action | [Created, Updated, Deleted, StateChanged] | Yes | -- | Read-only [All] | MudChip | N/A | |
| ChangedById | FK -> [Employee](#employee) | No | null | Read-only [All] | EntitySelector (link) | N/A | nullable -- system-initiated changes may not have a user |
| Channel | [Web, WhatsApp, MCP, System] | Yes | -- | Read-only [All] | MudChip | N/A | Tracks which channel initiated the change |
| OldValues | JSON | No | null | Read-only [All] | field-value | N/A | Previous state of changed fields |
| NewValues | JSON | No | null | Read-only [All] | field-value | N/A | New state of changed fields |
| Timestamp | DateTime | Yes | Now | Read-only [All] | field-value | N/A | |
| | | | | **Navigation Properties** | | | |
| ChangedBy | [Employee](#employee)? | -- | -- | -- | EntitySelector (link) | -- (via ChangedById) | Resolved from ChangedById |

> Implemented via EF Core SaveChanges interceptor. Automatically captures all changes to Reviews, PIPs, CompetencyAssessments, Goals, and Feedback. Critical for compliance -- PIP data may surface in labor disputes. AuditLog records are immutable -- never updated or deleted.

### Goals & OKRs
[^ toc](#table-of-contents)

> **Summary**
>
> Goals are the objectives each employee works toward -- for example, "Increase production output by 15%." Each goal has measurable key results that define what success looks like in concrete numbers. Goals can cascade from organisation-wide targets down to team and individual levels, so everyone's work connects to the bigger picture.

![Goals & OKRs ERD](images/goals-erd.png)

#### Goal
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Draft | Active | Completed | Cancelled | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|-------|--------|-----------|-----------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | Set on creation, cannot change |
| Title | string | Yes | -- | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudTextField | Max 200 characters |
| Description | string | No | -- | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudTextField | |
| Type | [Individual, Team, Organization] | Yes | Individual | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | MudChip | MudSelect | **Deferred** -- Team/Organization types only meaningful with [Goal Cascading](#goal-cascading). MVP: always Individual. |
| ParentGoalId | FK -> Goal | No | null | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | EntitySelector (Draft only) | **Deferred** -- see [Goal Cascading](#goal-cascading). Field exists in schema but not exposed in UI. |
| PeriodStart | DateTime | No | -- | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudDatePicker | **Deferred** -- see [Goal Period Filtering](#goal-period-filtering). Field exists in schema but not exposed in UI. |
| PeriodEnd | DateTime | No | -- | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudDatePicker | **Deferred** -- see [Goal Period Filtering](#goal-period-filtering). Field exists in schema but not exposed in UI. |
| Status | [Draft, Active, Completed, Cancelled] | Yes | Draft | Edit [HRAdmin, Manager, DeptHead] | Edit [HRAdmin, Manager, DeptHead] | Read-only [All] | Read-only [All] | MudChip | MudSelect | See status transitions below |
| DueDate | DateTime | No | -- | Edit [All] | Edit [All] | Read-only [All] | Read-only [All] | field-value | MudDatePicker | Must be future date on creation |
| Weight | int | Yes | 100 | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudNumericField | 0-100. All of an employee's goals should sum to 100% |
| ManualProgress | int | -- | 0 | Read-only [All] | Edit [All] (progress only) | Read-only [All] | Read-only [All] | field-value (computed) | MudNumericField | Used when Goal has no Key Results; otherwise CalculatedProgress (computed from Key Results) is shown |
| KeyResults | Collection of [KeyResult](#key-result) | No | -- | Edit [All] | Edit [All] (progress only) | Read-only [All] | Read-only [All] | InlineChildEditor (table) | InlineChildEditor (editable, status-dependent) | Current values editable while Active. 0-5 per goal |
| | | | | **Navigation Properties** | | | | | | |
| Employee | [Employee](#employee) | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via EmployeeId) | Resolved from EmployeeId |
| ParentGoal | [Goal](#goal)? | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via ParentGoalId) | Resolved from ParentGoalId |
| ChildGoals | Collection<[Goal](#goal)> | -- | -- | -- | -- | -- | -- | RelatedCollection (expandable list) | RelatedCollection (read-only) | Inverse of Goal.ParentGoalId |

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

| Attribute | Type | Required | Default | Draft (parent) | Active (parent) | Completed (parent) | Cancelled (parent) | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|----------------|-----------------|--------------------|--------------------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| GoalId | FK -> [Goal](#goal) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | Set on creation |
| Title | string | Yes | -- | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudTextField | |
| TargetValue | decimal | Yes | 100 | Edit [All] | Edit [All] | Read-only [All] | Read-only [All] | field-value | MudNumericField | For Boolean unit, always 1 |
| CurrentValue | decimal | Yes | 0 | Read-only [All] | Edit [All] | Read-only [All] | Read-only [All] | field-value | MudNumericField | Updated via progress tracking |
| Unit | [Percentage, Number, Currency, Boolean] | Yes | Percentage | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudSelect | Determines input type in UI |
| Status | [OnTrack, AtRisk, Behind] | Yes | OnTrack | Read-only [All] | Read-only [All] (calculated) | Read-only [All] | Read-only [All] | MudChip | N/A | Derived from CurrentValue vs TargetValue and DueDate |
| | | | | **Navigation Properties** | | | | | | |
| Goal | [Goal](#goal) | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via GoalId) | Resolved from GoalId |

> Each Goal has 0-5 measurable Key Results. Goals can cascade (ParentGoalId) from org-level down to individual. When a Goal has Key Results, Progress is calculated as the weighted average of Key Result completion percentages.

### Performance Reviews
[^ toc](#table-of-contents)

> **Summary**
>
> This covers the full lifecycle of performance reviews. HR creates a review cycle (e.g., "Q1 2026 Review"), configures which perspectives to include (self-assessment, manager review, peer feedback, upward reviews), and the system automatically generates all the individual reviews. Managers nominate peer reviewers, employees complete their assessments, and HR can calibrate ratings across the organisation before finalising results.

![Performance Reviews ERD](images/reviews-erd.png)

#### ReviewCycle
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Setup | Open | InProgress | Calibration | Closed | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|-------|------|------------|-------------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| Name | string | Yes | -- | Edit [HRAdmin] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudTextField | e.g. "Q1 2026 Review" |
| Type | [Annual, SemiAnnual, Quarterly, Custom] | Yes | -- | Edit [HRAdmin] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | MudChip | MudSelect | |
| Perspectives | JSON array of [Self, Manager, Peer, DirectReport] | Yes | -- | Edit [HRAdmin] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | MudChip | MudSelect (multi) | Configurable per cycle |
| DepartmentScope | JSON array of DepartmentIds | No | null | Edit [HRAdmin] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | LinkableCollection (expandable list) | EntitySelector (search + preview, multi) | null = org-wide |
| StartDate | DateTime | Yes | -- | Edit [HRAdmin] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudDatePicker | |
| EndDate | DateTime | Yes | -- | Edit [HRAdmin] | Edit [HRAdmin] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudDatePicker | Can extend deadline while Open |
| Status | [Setup, Open, InProgress, Calibration, Closed] | Yes | Setup | Edit [HRAdmin] | Edit [HRAdmin] | Edit [HRAdmin] | Edit [HRAdmin] | Read-only [All] | MudChip | MudSelect | See status transitions below |
| Questions | Collection of [ReviewQuestion](#review-question) | No | -- | Edit [HRAdmin] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | InlineChildEditor (table) | InlineChildEditor (editable, status-dependent) | |
| Nominations | Collection of [PeerNomination](#peer-nomination) | No | -- | Edit [HRAdmin] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | InlineChildEditor (table) | InlineChildEditor (editable, status-dependent) | |
| | | | | **Navigation** | | | | | **Properties** | | |
| Reviews | Collection<[Review](#review)> | -- | -- | -- | -- | -- | -- | -- | RelatedCollection (expandable list) | RelatedCollection (read-only) | Inverse of Review.CycleId |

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

| Attribute | Type | Required | Default | NotStarted | InProgress | Submitted | Acknowledged | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|------------|------------|-----------|--------------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| CycleId | FK -> [ReviewCycle](#reviewcycle) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | The person being reviewed |
| ReviewerId | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | The person giving the review |
| Type | [Self, Manager, Peer, DirectReport] | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | MudChip | N/A | Set during generation |
| Status | [NotStarted, InProgress, Submitted, Acknowledged] | Yes | NotStarted | Edit [All] | Edit [All] | Edit [All] | Read-only [All] | MudChip | MudSelect | See status transitions below |
| OverallRating | int (1-5) | No | null | Hidden | Edit [All] | Read-only [All] | Read-only [All] | field-value | MudNumericField | Editable by HR during Calibration phase |
| SubmittedAt | DateTime | No | null | Hidden | Hidden | Read-only [All] | Read-only [All] | field-value | N/A | Set automatically on submission |
| Responses | Collection of [ReviewResponse](#review-response) | No | -- | Hidden | Edit [All] | Read-only [All] | Read-only [All] | InlineChildEditor (table) | InlineChildEditor (editable, status-dependent) | |
| | | | | **Navigation** | **Properties** | | | | | |
| Cycle | [ReviewCycle](#reviewcycle) | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via CycleId) | Resolved from CycleId |
| Employee | [Employee](#employee) | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via EmployeeId) | Resolved from EmployeeId |
| Reviewer | [Employee](#employee) | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via ReviewerId) | Resolved from ReviewerId |
| PeerNominations | Collection<[PeerNomination](#peer-nomination)> | -- | -- | -- | -- | -- | -- | RelatedCollection (expandable list) | RelatedCollection (read-only) | Nominations for this review |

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

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| CycleId | FK -> [ReviewCycle](#reviewcycle) | Yes | -- | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | |
| Text | string | Yes | -- | Edit [HRAdmin] | field-value | MudTextField | The question text |
| Category | string | No | -- | Edit [HRAdmin] | field-value | MudTextField | For grouping in the UI |
| Type | [Rating, Text, Both] | Yes | -- | Edit [HRAdmin] | MudChip | MudSelect | Determines expected response format |
| SortOrder | int | Yes | 0 | Edit [HRAdmin] | field-value | MudNumericField | Display order within the review form |
| | | | | **Navigation Properties** | | | |
| Cycle | [ReviewCycle](#reviewcycle) | -- | -- | -- | EntitySelector (link) | -- (via CycleId) | Resolved from CycleId |
| Responses | Collection<[ReviewResponse](#review-response)> | -- | -- | -- | RelatedCollection (expandable list) | RelatedCollection (read-only) | Inverse of ReviewResponse.QuestionId |

> Review questions are defined during the Setup phase of a ReviewCycle and are immutable once the cycle moves to Open.

#### Review Response
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| ReviewId | FK -> [Review](#review) | Yes | -- | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | |
| QuestionId | FK -> [ReviewQuestion](#review-question) | Yes | -- | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | |
| Rating | int (1-5) | No | null | Edit [All] | field-value | MudNumericField | Required when question Type is Rating or Both |
| Comment | string | No | null | Edit [All] | field-value | MudTextField | Required when question Type is Text or Both |
| | | | | **Navigation Properties** | | | |
| Review | [Review](#review) | -- | -- | -- | EntitySelector (link) | -- (via ReviewId) | Resolved from ReviewId |
| Question | [ReviewQuestion](#review-question) | -- | -- | -- | EntitySelector (link) | -- (via QuestionId) | Resolved from QuestionId |

#### Peer Nomination
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Pending | Approved | Rejected | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|---------|----------|----------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| CycleId | FK -> [ReviewCycle](#reviewcycle) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | The person being reviewed |
| NominatedPeerId | FK -> [Employee](#employee) | Yes | -- | Edit [HRAdmin, Manager, DeptHead] | Read-only [All] | Read-only [All] | EntitySelector (link) | EntitySelector (search + preview) | The nominated peer reviewer |
| NominatedById | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | The manager who nominated |
| Status | [Pending, Approved, Rejected] | Yes | Pending | Edit [HRAdmin] | Read-only [All] | Read-only [All] | MudChip | MudSelect | HR Admin approves/rejects |
| | | | | **Navigation** | **Properties** | | | | |
| Cycle | [ReviewCycle](#reviewcycle) | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via CycleId) | Resolved from CycleId |
| Employee | [Employee](#employee) | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via EmployeeId) | Resolved from EmployeeId |
| NominatedPeer | [Employee](#employee) | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via NominatedPeerId) | Resolved from NominatedPeerId |
| NominatedBy | [Employee](#employee) | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via NominatedById) | Resolved from NominatedById |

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

![Continuous Feedback ERD](images/feedback-erd.png)

#### Feedback
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| FromId | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | The sender |
| ToId | FK -> [Employee](#employee) | Yes | -- | Edit [All] | EntitySelector (link) | EntitySelector (search + preview) | The recipient |
| Content | string | Yes | -- | Edit [All] | field-value | MudTextField | |
| Type | [Praise, Constructive] | Yes | -- | Edit [All] | MudChip | MudSelect | |
| Visibility | [Public, Private, ManagerOnly] | Yes | Private | Edit [All] | field-value | MudSelect | Controls who can see beyond sender and recipient |
| RequestId | FK -> [FeedbackRequest](#feedback-request) | No | null | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | Links to the request if this feedback was solicited |
| CreatedAt | DateTime | Yes | Now | Read-only [All] | field-value | N/A | |
| | | | | **Navigation Properties** | | | |
| From | [Employee](#employee) | -- | -- | -- | EntitySelector (link) | -- (via FromId) | Resolved from FromId |
| To | [Employee](#employee) | -- | -- | -- | EntitySelector (link) | -- (via ToId) | Resolved from ToId |
| Request | [FeedbackRequest](#feedback-request)? | -- | -- | -- | EntitySelector (link) | -- (via RequestId) | Resolved from RequestId |

> Feedback is immutable once created -- it cannot be edited or deleted by the sender. Feedback can be spontaneous or in response to a [FeedbackRequest](#feedback-request).

#### Feedback Request
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Pending | Completed | Declined | Expired | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|---------|-----------|----------|---------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| RequesterId | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | |
| ResponderId | FK -> [Employee](#employee) | Yes | -- | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | EntitySelector (search + preview) | |
| Message | string | No | null | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudTextField | Optional context for the responder |
| Status | [Pending, Completed, Declined, Expired] | Yes | Pending | Edit [All] | Read-only [All] | Read-only [All] | Read-only [All] | MudChip | MudSelect | See status transitions below |
| | | | | **Navigation** | **Properties** | | | | | |
| Requester | [Employee](#employee) | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via RequesterId) | Resolved from RequesterId |
| Responder | [Employee](#employee) | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via ResponderId) | Resolved from ResponderId |
| Feedback | [Feedback](#feedback)? | -- | -- | -- | -- | -- | -- | RelatedCollection (expandable list) | RelatedCollection (read-only) | Inverse of Feedback.RequestId |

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

![Competency Frameworks ERD](images/competencies-erd.png)

#### Competency
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| Name | string | Yes | -- | Edit [HRAdmin] | field-value | MudTextField | e.g. "Leadership", "Safety Compliance" |
| Description | string | No | -- | Edit [HRAdmin] | field-value | MudTextField | |
| Category | string | No | -- | Edit [HRAdmin] | field-value | MudTextField | For grouping in the UI |
| | | | | **Navigation Properties** | | | |
| RoleCompetencies | Collection<[RoleCompetency](#role-competency)> | -- | -- | -- | InlineChildEditor (table) | InlineChildEditor (editable table) | Inverse of RoleCompetency.CompetencyId |
| Assessments | Collection<[CompetencyAssessment](#competency-assessment)> | -- | -- | -- | RelatedCollection (expandable list) | RelatedCollection (read-only) | Inverse of CompetencyAssessment.CompetencyId |

> Competencies are defined by HR Admin and are shared across the organisation. They are linked to specific job titles via [RoleCompetency](#role-competency).

#### JobTitle
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| Name | string | Yes | -- | Edit [HRAdmin] | field-value | MudTextField | Normalised title, e.g. "Senior Engineer" |
| SageTitle | string | Yes | -- | Read-only [All] | field-value + sage-label | Read-only (Sage) | Raw title from Sage, for mapping |
| JobLevel | string | No | null | Edit [HRAdmin] | field-value | MudTextField | |
| | | | | **Navigation Properties** | | | |
| Employees | Collection<[Employee](#employee)> | -- | -- | -- | RelatedCollection (expandable list) | RelatedCollection (read-only) | Inverse of Employee.JobTitleId |
| RoleCompetencies | Collection<[RoleCompetency](#role-competency)> | -- | -- | -- | InlineChildEditor (table) | InlineChildEditor (editable table) | Inverse of RoleCompetency.JobTitleId |

> [Employee](#employee).Title is mapped to a JobTitle record during Sage sync. New unique titles from Sage are auto-created as JobTitle records; HR Admin then maps them to competency profiles.

#### Role Competency
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| JobTitleId | FK -> [JobTitle](#job-title) | Yes | -- | Edit [HRAdmin] | EntitySelector (link) | EntitySelector (search + preview) | |
| CompetencyId | FK -> [Competency](#competency) | Yes | -- | Edit [HRAdmin] | EntitySelector (link) | EntitySelector (search + preview) | |
| ExpectedLevel | int (1-5) | Yes | -- | Edit [HRAdmin] | field-value | MudNumericField | The proficiency level expected for this role |
| | | | | **Navigation Properties** | | | |
| JobTitle | [JobTitle](#job-title) | -- | -- | -- | EntitySelector (link) | -- (via JobTitleId) | Resolved from JobTitleId |
| Competency | [Competency](#competency) | -- | -- | -- | EntitySelector (link) | -- (via CompetencyId) | Resolved from CompetencyId |

> Links competencies to job titles with expected proficiency levels. Managed by HR Admin.

#### Competency Assessment
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | Edit [Manager, DeptHead] | EntitySelector (link) | EntitySelector (search + preview) | |
| CompetencyId | FK -> [Competency](#competency) | Yes | -- | Edit [Manager, DeptHead] | EntitySelector (link) | EntitySelector (search + preview) | |
| Level | int (1-5) | Yes | -- | Edit [Manager, DeptHead] | field-value | MudNumericField | Assessed proficiency level |
| AssessedById | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | |
| ReviewId | FK -> [Review](#review) | No | null | Edit [Manager, DeptHead] | EntitySelector (link) | EntitySelector (search + preview) | Can be linked to a formal review |
| AssessedAt | DateTime | Yes | Now | Read-only [All] | field-value | N/A | |
| | | | | **Navigation Properties** | | | |
| Employee | [Employee](#employee) | -- | -- | -- | EntitySelector (link) | -- (via EmployeeId) | Resolved from EmployeeId |
| Competency | [Competency](#competency) | -- | -- | -- | EntitySelector (link) | -- (via CompetencyId) | Resolved from CompetencyId |
| AssessedBy | [Employee](#employee) | -- | -- | -- | EntitySelector (link) | -- (via AssessedById) | Resolved from AssessedById |
| Review | [Review](#review)? | -- | -- | -- | EntitySelector (link) | -- (via ReviewId) | Resolved from ReviewId |

> Assessments can happen during reviews or independently. Immutable once created -- a new assessment supersedes the old one. Tracked in [AuditLog](#audit-log).

### Performance Improvement Plans (PIPs)
[^ toc](#table-of-contents)

> **Summary**
>
> A Performance Improvement Plan is a formal process for employees who are underperforming. HR or a manager creates a PIP with a clear reason, specific improvement goals, a timeframe, and regular check-in dates. The system tracks every step with a full audit trail, which is critical because PIP records may be needed as evidence in labour disputes or disciplinary proceedings.

![Performance Improvement Plans ERD](images/pips-erd.png)

#### PIP
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Draft | Active | Extended | Completed | Terminated | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|-------|--------|----------|-----------|------------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | Set on creation |
| InitiatedById | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | Manager or HR who created it |
| Reason | string | Yes | -- | Edit [HRAdmin, Manager] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudTextField | Justification for the PIP |
| StartDate | DateTime | Yes | -- | Edit [HRAdmin, Manager] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudDatePicker | |
| EndDate | DateTime | Yes | -- | Edit [HRAdmin, Manager] | Edit [HRAdmin, Manager] | Edit [HRAdmin, Manager] | Read-only [All] | Read-only [All] | field-value | MudDatePicker | Can be extended |
| Status | [Draft, Active, Extended, Completed, Terminated] | Yes | Draft | Edit [HRAdmin, Manager] | Edit [HRAdmin, Manager] | Edit [HRAdmin, Manager] | Read-only [All] | Read-only [All] | MudChip | MudSelect | See status transitions below |
| Goals | Collection of [PIPGoal](#pip-goal) | Yes | -- | Edit [HRAdmin, Manager] | Edit [HRAdmin, Manager] | Edit [HRAdmin, Manager] | Read-only [All] | Read-only [All] | InlineChildEditor (table) | InlineChildEditor (editable, status-dependent) | At least 1 required |
| CheckIns | Collection of [PIPCheckIn](#pip-check-in) | No | -- | Hidden | Edit [HRAdmin, Manager] | Edit [HRAdmin, Manager] | Read-only [All] | Read-only [All] | InlineChildEditor (table) | InlineChildEditor (editable, status-dependent) | |
| | | | | **Navigation** | **Properties** | | | | | | |
| Employee | [Employee](#employee) | -- | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via EmployeeId) | Resolved from EmployeeId |
| InitiatedBy | [Employee](#employee) | -- | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via InitiatedById) | Resolved from InitiatedById |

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

| Attribute | Type | Required | Default | Draft (parent) | Active (parent) | Extended (parent) | Completed (parent) | Terminated (parent) | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|----------------|-----------------|-------------------|--------------------|--------------------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| PIPId | FK -> [PIP](#pip) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | |
| Title | string | Yes | -- | Edit [HRAdmin, Manager] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudTextField | |
| Target | string | Yes | -- | Edit [HRAdmin, Manager] | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | MudTextField | Measurable success criteria |
| Status | [NotStarted, InProgress, Met, NotMet] | Yes | NotStarted | Edit [HRAdmin, Manager] | Edit [HRAdmin, Manager] | Edit [HRAdmin, Manager] | Read-only [All] | Read-only [All] | MudChip | MudSelect | Individual status changes tracked in AuditLog |
| SortOrder | int | Yes | 0 | Edit [HRAdmin, Manager] | Edit [HRAdmin, Manager] | Edit [HRAdmin, Manager] | Read-only [All] | Read-only [All] | field-value | MudNumericField | |
| | | | | **Navigation** | **Properties** | | | | | | |
| PIP | [PIP](#pip) | -- | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via PIPId) | Resolved from PIPId |

> Each PIP has 1+ goals as separate records for proper audit trail -- individual goal status changes are tracked in [AuditLog](#audit-log).

#### PIP Check-In
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| PIPId | FK -> [PIP](#pip) | Yes | -- | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | |
| Date | DateTime | Yes | Now | Edit [HRAdmin, Manager] | field-value | MudDatePicker | |
| Notes | string | Yes | -- | Edit [HRAdmin, Manager] | field-value | MudTextField | |
| Progress | [OnTrack, NeedsImprovement, Insufficient] | Yes | -- | Edit [HRAdmin, Manager] | MudChip | MudSelect | |
| | | | | **Navigation Properties** | | | |
| PIP | [PIP](#pip) | -- | -- | -- | EntitySelector (link) | -- (via PIPId) | Resolved from PIPId |

> Check-ins are immutable once created. They serve as a timestamped record of progress during the PIP. Scheduled via `PIPCheckInReminderJob` (see [Background Job Engine](#background-job-engine)).

### WhatsApp Channel Entities
[^ toc](#table-of-contents)

> **Summary**
>
> This tracks every WhatsApp conversation between the system and an employee. Each conversation is a "session" that records which action the employee is performing (e.g., updating a goal or submitting a review), what step they are on, and every message exchanged. Sessions automatically expire after 30 minutes of inactivity to keep things tidy.

![WhatsApp Channel Entities ERD](images/whatsapp-erd.png)

#### Conversation Session
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Active | Completed | Expired | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-----------|---------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| EmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | |
| PhoneNumber | string | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | field-value | Read-only (immutable after creation) | WhatsApp phone number |
| Status | [Active, Completed, Expired] | Yes | Active | Read-only [All] | Read-only [All] | Read-only [All] | MudChip | N/A | System-managed |
| CurrentFlowId | string | No | null | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | Identifies the active conversation flow |
| FlowState | JSON string | No | null | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | Flow-specific state blob, cleared on complete/expire |
| LastActivityAt | DateTime | Yes | Now | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | Updated on each interaction |
| | | | | **Navigation** | **Properties** | | | | |
| Employee | [Employee](#employee) | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via EmployeeId) | Resolved from EmployeeId |
| Messages | Collection<[MessageLog](#message-log)> | -- | -- | -- | -- | -- | RelatedCollection (expandable list) | RelatedCollection (read-only) | Inverse of MessageLog.SessionId |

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

| Attribute | Type | Required | Default | Access | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | field-value | N/A | |
| Direction | [Inbound, Outbound] | Yes | -- | Read-only [All] | MudChip | N/A | |
| PhoneNumber | string | Yes | -- | Read-only [All] | field-value | N/A | WhatsApp phone number |
| MessageText | string | Yes | -- | Read-only [All] | field-value | N/A | Message content |
| Timestamp | DateTime | Yes | Now | Read-only [All] | field-value | N/A | |
| SessionId | FK -> [ConversationSession](#conversation-session) | No | null | Read-only [All] | EntitySelector (link) | N/A | null for messages outside a session |
| | | | | **Navigation Properties** | | | |
| Session | [ConversationSession](#conversation-session)? | -- | -- | -- | EntitySelector (link) | -- (via SessionId) | Resolved from SessionId |

> Message logs are immutable -- they serve as a complete record of all WhatsApp communication.

## Notifications
[^ toc](#table-of-contents)

> **Summary**
>
> The notification system keeps everyone informed about what needs their attention. It sends reminders about upcoming review deadlines, alerts when feedback is received, PIP check-in reminders, and sync error reports for HR. Notifications are delivered through each employee's preferred channel -- an in-app bell for web users, WhatsApp messages for field workers, or email for critical alerts. Failed deliveries are automatically retried up to three times.

![Notifications ERD](images/notifications-erd.png)

#### Notification
[^ toc](#table-of-contents)

| Attribute | Type | Required | Default | Pending | Sent | Delivered | Failed | Read Only Pattern | Edit Pattern | Business Rules |
|-----------|------|----------|---------|---------|------|-----------|--------|-------------------|--------------|----------------|
| Id | Guid (PK) | Yes | Auto | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| RecipientEmployeeId | FK -> [Employee](#employee) | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | EntitySelector (link) | Read-only (immutable after creation) | |
| Channel | [WhatsApp, Email] | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | MudChip | N/A | Based on employee's PreferredChannel |
| Status | [Pending, Sent, Delivered, Failed] | Yes | Pending | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | MudChip | N/A | System-managed |
| Subject | string | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| MessageContent | string | Yes | -- | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | |
| RetryCount | int | Yes | 0 | Read-only [All] | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | Max 3 retries |
| SentAt | DateTime | No | null | Hidden | Read-only [All] | Read-only [All] | Read-only [All] | field-value | N/A | Set when sent |
| DeliveredAt | DateTime | No | null | Hidden | Hidden | Read-only [All] | Read-only [All] | field-value | N/A | Set when delivered |
| FailureReason | string | No | null | Hidden | Hidden | Hidden | Read-only [All] | field-value | N/A | Reason for last failure |
| | | | | **Navigation** | **Properties** | | | | | |
| Recipient | [Employee](#employee) | -- | -- | -- | -- | -- | -- | EntitySelector (link) | -- (via RecipientEmployeeId) | Resolved from RecipientEmployeeId |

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

#### Keyboard-First Editing Principle
[^ toc](#table-of-contents)

All entity forms must be fully operable via keyboard. Mouse is a fallback, not a requirement.

- Tab rotation must work across all editable fields in every form
- Field order array must match visual top-to-bottom layout
- Date and select inputs must support keyboard entry (no mouse-only pickers)
- Auto-focus first editable field when entering New or Edit mode
- Invalid input preserves error state for re-opening (does not silently discard)

See the [CRUD Entity Form Standard](2026-03-22-crud-entity-form-standard.md) for full implementation details (Pattern 5 sub-sections: Keyboard-First Principle, Immediate Binding, Field-Specific Parsers, preventDefault Ban).

#### Navigation Conventions
[^ toc](#table-of-contents)

- Post-creation: navigate to entity list with `?highlight={id}`, not to detail view (see [CRUD Entity Form Standard](2026-03-22-crud-entity-form-standard.md) Pattern 7: Post-Creation List Highlight)
- Same-component navigation: use `OnParametersSetAsync` to detect parameter changes when the `Id` route parameter changes on the same Blazor component
- Avoid `forceLoad: true` unless navigating between routes on the same Blazor component where stale state cannot be cleared otherwise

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

### Data Sync Page — Two Separate Workflows

The sync upload page presents **two distinct UI sections** for importing employee data. When an Excel file is uploaded, the system **auto-detects which format** was uploaded based on column headers and routes to the appropriate workflow.

#### PMS Bulk Edit

Manages PMS-owned employee data and adds new employees via Excel export/import:

1. **Export** current employee list as `.xlsx` from the web UI
2. **Edit** the file — modify PMS-owned columns or add new rows
3. **Upload** the changed file — auto-detected by the presence of the `Id` column
4. **Preview** changes before applying — shows New, Update, Unchanged, and Error actions
5. **Confirm** to apply changes

**Matching:** Uses the internal PMS `Id` to match existing employees.

**Exported columns:**

| Column | Editable | Notes |
|--------|----------|-------|
| Id | No | Internal PMS identifier (leave blank for new employees) |
| FirstName | New only | Required for new employees; read-only for existing |
| LastName | New only | Required for new employees; read-only for existing |
| Email | New only | Read-only for existing employees |
| Title, JobLevel, Department, Manager, HireDate | No | Sage-sourced reference fields (greyed out) |
| Role | Yes | PMS role flags (e.g. "Employee", "Employee, Manager") |
| PhoneNumber | Yes | Contact number |
| PreferredChannel | Yes | Web or WhatsApp |

**Adding new employees:** Leave the `Id` column blank, fill in FirstName, LastName (required), and optionally Email, Role, PhoneNumber, PreferredChannel. New employees appear in the preview as "New" before confirmation.

**Scope:** Only updates PMS-owned fields (Role, PhoneNumber, PreferredChannel). No deactivation logic — employees not in the file are simply left unchanged.

#### Sage Import

Syncs Sage-sourced employee data from an exported Sage file:

**Matching:** Uses `SageEmployeeId` to match existing employees.

**Updated fields:** Name, Email, Title, JobLevel, Department, Manager, HireDate, Status — all Sage-owned fields.

**Deactivation:** Employees present in PMS but absent from the Sage import file can be marked Inactive (with preview and confirmation).

**Auto-detection:** The system identifies a Sage import file by the presence of `SageEmployeeId` in the column headers (and absence of the PMS `Id` column).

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




## Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | 2026-03-18 | Initial design spec |
| 1.1 | 2026-03-18 | Audit trail, WhatsApp security, notifications enhancements |
| 1.2 | 2026-03-19 | Added UI Theme section (MudBlazor customization); clarified Data Sync page as two separate workflows (PMS Bulk Edit vs Sage Import) with auto-detection |
