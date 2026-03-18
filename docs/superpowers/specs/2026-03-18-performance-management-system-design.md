# Performance Management System — Design Spec

## Overview

A Human Performance Management System (PMS) for an enterprise company with 1000+ employees. The system serves a workforce that is 80% blue collar (smartphone/WhatsApp only) and 20% white collar (laptop/web browser). Sage is the system of record for employee and department data.

The HR Director needs the system usable within weeks, so it will be delivered as a phased MVP: foundation and core modules first, additional modules added weekly.

## Goals

- Provide a unified performance management platform accessible to all employees regardless of device
- Support full employee participation via two channels: web application and WhatsApp
- Integrate with Sage as the single source of truth for employee and org structure data
- Enable configurable review cycles with 360-degree feedback perspectives
- Deliver measurable goals (OKRs), continuous feedback, competency tracking, and PIPs
- Give HR Admins and Executives visibility into org-wide performance through analytics

## Non-Goals

- Payroll or compensation management (stays in Sage)
- Learning Management System (LMS) — may be a future addition
- Recruitment or onboarding workflows
- Time and attendance tracking

## User Roles

Five-tier role model with hierarchical visibility:

| Role | Access | Channel |
|------|--------|---------|
| **Employee** | Own goals, reviews, feedback, competencies | Web or WhatsApp |
| **Manager** | Everything for direct reports + own data | Web or WhatsApp |
| **Department Head** | Everything for their department | Web (primary) |
| **HR Admin** | Full system access, configuration, all employee data | Web only |
| **Executive** | Org-wide analytics and dashboards, read-only | Web only |

Access control: Managers see their direct reports. HR Admin sees everyone. Department Heads see their department. Executives see aggregate data.

## Architecture

### Tech Stack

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
| State Management | Stateless (NuGet) | State machines for all entity workflows |
| Integration | Sage API client | Sync employees and departments |

### Clean Architecture

```
PMS.sln
├── src/
│   ├── PMS.Domain/           — Entities, enums, value objects, state machine configs
│   ├── PMS.Application/      — Use cases, DTOs, interfaces, validators
│   ├── PMS.Infrastructure/   — EF Core, Sage API client, email service
│   ├── PMS.WhatsApp/         — Conversation engine, flow definitions, WhatsApp API client
│   ├── PMS.API/              — ASP.NET Core Web API + WhatsApp webhook endpoints
│   └── PMS.Web/              — Blazor WASM frontend
├── tests/
│   ├── PMS.UnitTests/
│   └── PMS.IntegrationTests/
```

### System Flow

```
┌─────────────────┐     ┌─────────────────────┐
│  Blazor WASM    │     │  WhatsApp Business   │
│  (White collar) │     │  (Blue collar)       │
└────────┬────────┘     └──────────┬───────────┘
         │ HTTPS                   │ Webhooks
         ▼                         ▼
┌─────────────────────────────────────────────┐
│           ASP.NET Core Web API              │
│  ┌───────────────┐  ┌────────────────────┐  │
│  │  Controllers  │  │ Conversation Engine │  │
│  └───────┬───────┘  └─────────┬──────────┘  │
│          └──────────┬─────────┘             │
│                     ▼                        │
│          Application Layer (Use Cases)       │
└─────────────────────┬───────────────────────┘
                      │ EF Core
                      ▼
              ┌──────────────┐    ┌──────────┐
              │  PostgreSQL  │    │ Sage API  │
              └──────────────┘    └──────────┘
```

Both channels call the same Application layer use cases. The Conversation Engine translates between WhatsApp message formats and the API's request/response model.

## Data Model

### Foundation Entities

**Employee**
- `Id` (Guid, PK)
- `SageEmployeeId` (string) — maps to Sage record
- `Email`, `FirstName`, `LastName`
- `Title`, `JobLevel`
- `ManagerId` (FK → Employee, self-referencing)
- `DepartmentId` (FK → Department)
- `Role` (enum: Employee, Manager, DepartmentHead, HRAdmin, Executive)
- `PhoneNumber` — for WhatsApp channel identification
- `PreferredChannel` (enum: Web, WhatsApp)
- `HireDate`
- `Status` (Active, Inactive)

**Department**
- `Id` (Guid, PK)
- `SageDepartmentId` (string) — maps to Sage record
- `Name`
- `ParentDepartmentId` (FK → Department, self-referencing for org hierarchy)
- `HeadId` (FK → Employee)

**SageSync**
- `Id` (Guid, PK)
- `SyncedAt` (DateTime)
- `Status` (Pending, Running, Completed, Failed)
- `EmployeesProcessed`, `DepartmentsProcessed` (int)
- `EmployeesCreated`, `EmployeesUpdated` (int)
- `Errors` (JSON)

Sage is the source of truth. Employee and Department records are synced on a schedule or on-demand. Fields sourced from Sage are read-only in the PMS.

### Goals & OKRs

**Goal**
- `Id` (Guid, PK)
- `EmployeeId` (FK → Employee)
- `Title`, `Description`
- `Type` (enum: Individual, Team, Organization)
- `ParentGoalId` (FK → Goal, nullable — for goal cascading)
- `Period` (string, e.g. "Q1 2026")
- `Status` — state machine: Draft → Active → Completed | Cancelled
- `DueDate`
- `Progress` (int, 0-100)

**KeyResult**
- `Id` (Guid, PK)
- `GoalId` (FK → Goal)
- `Title`
- `TargetValue`, `CurrentValue` (decimal)
- `Unit` (enum: Percentage, Number, Currency, Boolean)
- `Status` (enum: OnTrack, AtRisk, Behind)

Each Goal has 1-5 measurable Key Results. Goals can cascade (ParentGoalId) from org-level down to individual.

### Performance Reviews

**ReviewCycle**
- `Id` (Guid, PK)
- `Name` (e.g. "Q1 2026 Review")
- `Type` (enum: Annual, SemiAnnual, Quarterly, Custom)
- `Perspectives` (JSON array — configurable per cycle: Self, Manager, Peer, DirectReport)
- `StartDate`, `EndDate`
- `Status` — state machine: Setup → Open → InProgress → Calibration → Closed

**Review**
- `Id` (Guid, PK)
- `CycleId` (FK → ReviewCycle)
- `EmployeeId` (FK → Employee — the person being reviewed)
- `ReviewerId` (FK → Employee — the person giving the review)
- `Type` (enum: Self, Manager, Peer, DirectReport)
- `Status` — state machine: NotStarted → InProgress → Submitted → Acknowledged
- `OverallRating` (int, 1-5, nullable)
- `SubmittedAt` (DateTime, nullable)

**ReviewQuestion**
- `Id` (Guid, PK)
- `CycleId` (FK → ReviewCycle)
- `Text`, `Category`
- `Type` (enum: Rating, Text, Both)
- `SortOrder` (int)

**ReviewResponse**
- `Id` (Guid, PK)
- `ReviewId` (FK → Review)
- `QuestionId` (FK → ReviewQuestion)
- `Rating` (int, 1-5, nullable)
- `Comment` (text, nullable)

HR Admin configures which perspectives to include per review cycle. The system auto-generates Review records for each employee based on the cycle's perspective configuration.

### Continuous Feedback

**Feedback**
- `Id` (Guid, PK)
- `FromId` (FK → Employee)
- `ToId` (FK → Employee)
- `Content` (text)
- `Type` (enum: Praise, Constructive)
- `Visibility` (enum: Public, Private, ManagerOnly)
- `RequestId` (FK → FeedbackRequest, nullable)
- `CreatedAt`

**FeedbackRequest**
- `Id` (Guid, PK)
- `RequesterId` (FK → Employee)
- `ResponderId` (FK → Employee)
- `Message` (text, nullable)
- `Status` — state machine: Pending → Completed | Declined

Feedback can be spontaneous or in response to a request. Visibility controls who can see the feedback beyond the sender and recipient.

### Competency Frameworks

**Competency**
- `Id` (Guid, PK)
- `Name`, `Description`
- `Category` (string)

**RoleCompetency**
- `Id` (Guid, PK)
- `RoleTitle` (string — maps to Employee.Title)
- `CompetencyId` (FK → Competency)
- `ExpectedLevel` (int, 1-5)

**CompetencyAssessment**
- `Id` (Guid, PK)
- `EmployeeId` (FK → Employee)
- `CompetencyId` (FK → Competency)
- `Level` (int, 1-5)
- `AssessedById` (FK → Employee)
- `ReviewId` (FK → Review, nullable — can be linked to a formal review)
- `AssessedAt` (DateTime)

HR Admin defines competencies and assigns expected levels per role. Assessments can happen during reviews or independently.

### Performance Improvement Plans (PIPs)

**PIP**
- `Id` (Guid, PK)
- `EmployeeId` (FK → Employee)
- `InitiatedById` (FK → Employee)
- `Reason` (text)
- `Goals` (text)
- `StartDate`, `EndDate`
- `Status` — state machine: Draft → Active → Extended → Completed | Terminated

**PIPCheckIn**
- `Id` (Guid, PK)
- `PIPId` (FK → PIP)
- `Date` (DateTime)
- `Notes` (text)
- `Progress` (enum: OnTrack, NeedsImprovement, Insufficient)

### WhatsApp Channel Entities

**ConversationSession**
- `Id` (Guid, PK)
- `EmployeeId` (FK → Employee)
- `Channel` (enum: WhatsApp, Web)
- `WhatsAppPhoneNumber` (string, nullable)
- `CurrentFlow` (enum — e.g. GoalUpdate, ReviewSubmission, FeedbackGive, etc.)
- `CurrentStep` (int)
- `FlowData` (JSON — accumulated data for the current multi-step flow)
- `Status` (enum: Active, Completed, Expired)
- `StartedAt`, `LastActivityAt`

**MessageLog**
- `Id` (Guid, PK)
- `EmployeeId` (FK → Employee)
- `SessionId` (FK → ConversationSession, nullable)
- `Direction` (enum: Inbound, Outbound)
- `WhatsAppMessageId` (string)
- `MessageType` (enum: Text, Interactive, Template, etc.)
- `Content` (JSON)
- `SentAt`
- `DeliveryStatus` (enum: Sent, Delivered, Read, Failed)

## State Machines

All state transitions use the Stateless library. Each entity with a `Status` field has a corresponding state machine configuration in the Domain layer.

### Goal States
```
Draft ──→ Active ──→ Completed
                 └──→ Cancelled
```

### ReviewCycle States
```
Setup ──→ Open ──→ InProgress ──→ Calibration ──→ Closed
```

### Review States
```
NotStarted ──→ InProgress ──→ Submitted ──→ Acknowledged
```

### FeedbackRequest States
```
Pending ──→ Completed
        └──→ Declined
```

### PIP States
```
Draft ──→ Active ──→ Extended ──→ Completed
                 │           └──→ Terminated
                 └──→ Completed
                 └──→ Terminated
```

### ConversationSession States
```
Active ──→ Completed
       └──→ Expired (timeout after inactivity)
```

## WhatsApp Channel Design

### Authentication

Blue collar employees are identified by their phone number, which is linked to their Sage employee record. On first interaction:

1. Employee sends a message to the PMS WhatsApp Business number
2. System looks up the phone number against Employee.PhoneNumber
3. If found, the employee is authenticated and a session starts
4. If not found, the system replies asking them to contact HR

No passwords required. The phone number is the identity.

### Conversation Flows

Every PMS action that an employee can take maps to a WhatsApp conversation flow. Flows are multi-step interactions using WhatsApp's interactive message types:

- **Interactive Buttons** (up to 3 options) — for quick choices like ratings, approve/reject
- **List Messages** (up to 10 items) — for menus, goal lists, review navigation
- **Free Text** — for comments, descriptions, feedback content
- **Template Messages** — for proactive notifications (review reminders, deadlines)

Example flows:
- **Main Menu:** List message with options: My Goals, My Reviews, Give Feedback, My PIP, Help
- **Update Goal Progress:** Select goal (list) → Enter new progress % (text) → Confirm (buttons)
- **Submit Self-Assessment:** Per-question flow: show question → capture rating (buttons) → capture comment (text) → next question → final confirm
- **Give Feedback:** Select recipient (list/search) → Choose type: Praise/Constructive (buttons) → Write content (text) → Choose visibility (buttons) → Confirm

### Conversation Engine

The `PMS.WhatsApp` project contains:

- **Flow Definitions:** Each PMS action defined as a sequence of steps with message templates and input handlers
- **Session Manager:** Tracks where each user is in their current flow, handles timeout/expiry
- **WhatsApp API Client:** Sends/receives messages via WhatsApp Cloud API
- **Webhook Handler:** Receives inbound messages, routes to the correct flow/session
- **Message Builder:** Constructs WhatsApp interactive message payloads from flow step definitions

## Sage Integration

### Sync Strategy

- **Scheduled sync:** Runs on a configurable schedule (e.g. nightly)
- **On-demand sync:** HR Admin can trigger from the web UI
- **Direction:** One-way, Sage → PMS (Sage is source of truth)
- **Scope:** Employees and Departments

### Sync Process

1. Fetch all employees and departments from Sage API
2. Match by `SageEmployeeId` / `SageDepartmentId`
3. Create new records for unmatched Sage IDs
4. Update existing records where Sage data has changed
5. Mark employees as Inactive if no longer in Sage
6. Log results to SageSync record

### Synced Fields (Read-Only in PMS)

- Employee: Name, Email, Title, JobLevel, ManagerId, DepartmentId, HireDate, PhoneNumber
- Department: Name, ParentDepartmentId, HeadId

### PMS-Owned Fields

- Employee: Role (PMS role), PreferredChannel
- All performance data (goals, reviews, feedback, competencies, PIPs)

## Analytics & Reporting (Phase 5)

Reads across all modules. Key dashboards:

- **Goal Completion Rates** — by department, team, individual
- **Review Cycle Progress** — completion %, overdue reviews
- **Rating Distribution** — across org, by department, by manager (for calibration)
- **Feedback Activity** — volume, sentiment trends, participation rates
- **Competency Gaps** — actual vs. expected levels, by role/department
- **PIP Outcomes** — success rates, average duration
- **Channel Usage** — web vs. WhatsApp adoption, engagement metrics

Available to HR Admin (full detail) and Executives (aggregate/department level).

## Phased Delivery

| Phase | Timeline | Modules | Key Deliverables |
|-------|----------|---------|-----------------|
| 1 | Week 1-2 | Foundation + Goals & OKRs | Auth, Sage sync, org structure, employee directory, goal CRUD, key results, WhatsApp main menu + goal flows |
| 2 | Week 3 | Performance Reviews | Review cycles, configurable perspectives, review submission (web + WhatsApp), question management |
| 3 | Week 4 | Continuous Feedback + 360 | Spontaneous feedback, feedback requests, 360 review integration, WhatsApp feedback flows |
| 4 | Week 5 | Competencies + PIPs | Competency framework CRUD, assessments, PIP lifecycle, PIP check-ins |
| 5 | Week 6 | Analytics & Reporting | Dashboards, charts, export, org-wide insights |

Each phase delivers both the web UI and WhatsApp conversation flows for the module.

## Testing Strategy

- **Unit Tests:** Domain logic, state machine transitions, conversation flow steps
- **Integration Tests:** API endpoints, EF Core queries against test PostgreSQL, WhatsApp webhook handling
- **End-to-End:** Blazor UI tests, WhatsApp flow simulation tests
- **Test data:** Seeded with realistic org structure (departments, managers, reports) for development
