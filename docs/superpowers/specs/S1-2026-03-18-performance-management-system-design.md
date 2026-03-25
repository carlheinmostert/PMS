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

Department Head status is derived from `Department.HeadId`, not from Employee.Role. This means a Manager who is also a Department Head gets both permission scopes. The Role flags enum handles other multi-role cases (e.g., an HR Admin who is also a Manager).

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

### UI Theme

The Blazor web app uses a custom MudBlazor theme applied globally via `MudThemeProvider` in `App.razor`:

- **Secondary color:** Blue Grey 500 (`#607D8B`) — chosen for subtle, professional label styling
- **Attribute labels** use `Typo.caption` with `Color.Secondary` followed by a colon (e.g., "First Name:"), giving a consistent, understated look across detail views and forms

## Data Model

### Foundation Entities

**Employee**
- `Id` (Guid, PK)
- `SageEmployeeId` (string) — maps to Sage record
- `Email`, `FirstName`, `LastName`
- `Title`, `JobLevel`
- `ManagerId` (FK → Employee, self-referencing)
- `DepartmentId` (FK → Department)
- `Role` (flags enum: Employee, Manager, HRAdmin, Executive — supports multiple roles)
- `PhoneNumber` — for WhatsApp channel identification
- `PreferredChannel` (enum: Web, WhatsApp)
- `HireDate`
- `Status` (Active, Inactive)
- `CreatedAt`, `UpdatedAt` (DateTime)

All entities inherit `CreatedAt` and `UpdatedAt` from a `BaseEntity` class.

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

**AuditLog**
- `Id` (Guid, PK)
- `EntityType` (string — e.g. "Review", "PIP", "Goal")
- `EntityId` (Guid)
- `Action` (enum: Created, Updated, Deleted, StateChanged)
- `ChangedById` (FK → Employee)
- `Channel` (enum: Web, WhatsApp, System)
- `OldValues` (JSON, nullable)
- `NewValues` (JSON, nullable)
- `Timestamp` (DateTime)

Implemented via EF Core SaveChanges interceptor. Automatically captures all changes to Reviews, PIPs, CompetencyAssessments, Goals, and Feedback. Critical for compliance — PIP data may surface in labor disputes.

### Goals & OKRs

**Goal**
- `Id` (Guid, PK)
- `EmployeeId` (FK → Employee)
- `Title`, `Description`
- `Type` (enum: Individual, Team, Organization)
- `ParentGoalId` (FK → Goal, nullable — for goal cascading)
- `PeriodStart`, `PeriodEnd` (DateTime — structured period for reliable querying)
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

#### Review Generation

When a ReviewCycle transitions from **Setup → Open**, the system generates Review records:

1. **Scope:** All active employees (filterable by department during Setup)
2. **Self reviews:** One Review per employee (Type=Self, ReviewerId=EmployeeId)
3. **Manager reviews:** One Review per employee (Type=Manager, ReviewerId=ManagerId)
4. **Peer reviews:** Manager nominates 2-3 peers per employee during Setup; HR Admin can override
5. **Direct report reviews:** Auto-generated for employees who have direct reports (ReviewerId=each direct report)

Peer reviewer nomination is the only step requiring manual input before a cycle can move from Setup to Open.

#### Calibration

When a ReviewCycle transitions from **InProgress → Calibration**:

1. All reviews must be in Submitted status (or HR Admin forces the transition with overdue reviews flagged)
2. Calibration is a web-only workflow — HR Admin and Department Heads see rating distributions by department/manager
3. Managers can adjust OverallRating with a required justification comment (captured in AuditLog)
4. Employees see only the final post-calibration rating when the cycle moves to Closed
5. HR Admin approves the calibrated ratings to advance the cycle to Closed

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

**JobTitle** (lookup entity)
- `Id` (Guid, PK)
- `Name` (string — normalized title, e.g. "Senior Engineer")
- `SageTitle` (string — raw title from Sage, for mapping)
- `JobLevel` (string, nullable)

**RoleCompetency**
- `Id` (Guid, PK)
- `JobTitleId` (FK → JobTitle)
- `CompetencyId` (FK → Competency)
- `ExpectedLevel` (int, 1-5)

Employee.Title is mapped to a JobTitle record during Sage sync. New unique titles from Sage are auto-created as JobTitle records; HR Admin then maps them to competency profiles. The SageSync process includes JobTitle discovery as part of employee processing.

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
- `Goals` (JSON array — structured items with title, target, status)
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

## Notifications

**Notification**
- `Id` (Guid, PK)
- `EmployeeId` (FK → Employee)
- `Type` (enum — see triggers below)
- `Title`, `Body` (text)
- `EntityType` (string), `EntityId` (Guid) — link to related entity
- `Channel` (enum: Web, WhatsApp, Email)
- `Status` (enum: Pending, Sent, Delivered, Failed)
- `ScheduledAt`, `SentAt`
- `RetryCount` (int, max 3)

### Notification Triggers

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

- Web channel: In-app notification bell (stored in DB, fetched on page load)
- WhatsApp: Template messages for proactive notifications (require pre-approval from Meta), interactive messages for in-flow notifications
- Email: Fallback for web-only users and critical HR Admin alerts
- Failed deliveries retry up to 3 times with exponential backoff
- WhatsApp Cloud API rate limits: batch outbound messages, respect per-phone and per-business throughput limits
- A background worker (hosted service in ASP.NET Core) polls the Notification table for pending/scheduled notifications and processes delivery. Runs on a configurable interval (default: 30 seconds).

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
  │         │
  └──→ Cancelled
```
- **Setup → Open:** Triggered by HR Admin after peer nominations are complete. Generates Review records.
- **Open → InProgress:** Automatic when the first Review moves to InProgress.
- **InProgress → Calibration:** Triggered by HR Admin (may force-advance with overdue reviews flagged).
- **Calibration → Closed:** Triggered by HR Admin after approving calibrated ratings.
- **Setup/Open → Cancelled:** HR Admin can cancel a cycle that hasn't progressed past Open.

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
       └──→ Expired (timeout after 30 minutes of inactivity)
```

Session timeout is configurable (default: 30 minutes). Expired sessions discard uncommitted flow data. The employee can restart the flow from the main menu.

## WhatsApp Channel Design

### Authentication

Blue collar employees are identified by their phone number, which is linked to their Sage employee record. On first interaction:

1. Employee sends a message to the PMS WhatsApp Business number
2. System looks up the phone number against Employee.PhoneNumber
3. If found, the employee is authenticated and a session starts
4. If not found, the system replies asking them to contact HR

No passwords required. The phone number is the identity.

**First interaction flow:**
1. Employee sends any message to the PMS WhatsApp number
2. System looks up phone number → if found, prompts employee to set a 4-digit PIN
3. Employee sets PIN → confirmation message → main menu
4. If not found, system replies asking them to contact HR

**Security model:** Authentication relies on WhatsApp's sender identity guarantee — the Cloud API verifies the sender's phone number at the platform level. For sensitive actions (review submission, PIP acknowledgment, rating changes), the system requires the 4-digit PIN. The PIN can be reset by HR Admin. This mitigates SIM-swap and shared-device risks common in blue collar environments.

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

#### Conflict Resolution

Manager reassignment during an active review cycle:
- **In-progress reviews keep the original manager** as reviewer — the review was started under that relationship
- A new Review record is NOT auto-created for the new manager mid-cycle
- The next review cycle will use the updated manager from Sage
- HR Admin is notified of manager changes that affect in-progress reviews via a sync change report

Department changes during an active cycle:
- Reviews and goals remain under the original department for the current cycle
- Analytics reflect the department at the time of the review, not the current department
- `SageSync` logs all org structure changes for HR Admin review

### Synced Fields (Read-Only in PMS)

- Employee: Name, Email, Title, JobLevel, ManagerId, DepartmentId, HireDate, PhoneNumber
- Department: Name, ParentDepartmentId, HeadId

### PMS-Owned Fields

- Employee: Role (PMS role), PreferredChannel, WhatsApp PIN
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

- Employees marked Inactive retain all performance data (legal requirement)
- Soft-delete: Entities use `IsDeleted` + `DeletedAt` fields rather than hard deletes
- HR Admin can archive employees after a configurable retention period (default: 7 years)
- Archived data is read-only but remains queryable for compliance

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

## API Versioning

The API uses URL-based versioning (`/api/v1/goals`, `/api/v1/reviews`, etc.). Both the Blazor web client and WhatsApp webhook handler target a specific API version. This allows non-breaking evolution as modules are added during phased delivery.

## Testing Strategy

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
