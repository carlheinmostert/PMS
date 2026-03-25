# Phase 1: Test Matrix & Acceptance Criteria

> **Companion to:** [Phase 1 Implementation Plan](2026-03-19-pms-phase1-foundation-goals.md)
>
> This document tracks what we're testing, what "done" looks like, and the current pass/fail status of each item. Update this document as you test — just tell Claude what you tried and what happened.

---

## Table of Contents

- [Test Matrix](#test-matrix)
  - [Automated Tests (50 tests across 4 projects)](#automated-tests-50-tests-across-4-projects)
    - [Domain Tests (21 tests)](#domain-tests-21-tests)
    - [Application Tests (13 tests)](#application-tests-13-tests)
    - [Infrastructure Tests (14 tests)](#infrastructure-tests-14-tests)
    - [API Integration Tests (2 tests)](#api-integration-tests-2-tests)
  - [Test Gaps (not yet covered)](#test-gaps-not-yet-covered)
- [Acceptance Criteria -- Web App](#acceptance-criteria-web-app)
  - [Dashboard (`/`)](#dashboard)
  - [Goals (`/goals`, `/goals/new`, `/goals/{id}`, `/goals/{id}/edit`)](#goals-goals-goalsnew-goalsid-goalsidedit)
  - [Authentication & Authorization (`/login`, app bar)](#authentication--authorization-login-app-bar)
  - [CRUD Form Components](#crud-form-components)
  - [GoalList Standard Grid (`/goals`)](#goallist-standard-grid-goals)
  - [Form Refactors](#form-refactors)
  - [Employee Directory (`/employees`, `/employees/{id}`)](#employee-directory-employees-employeesid)
  - [Departments (`/departments`, `/departments/{id}`)](#departments-departments-departmentsid)
  - [Data Sync (`/admin/sync`)](#data-sync-adminsync)
  - [Login (`/login`)](#login-login)
  - [Navigation](#navigation)
  - [Organogram (`/organogram`)](#organogram-organogram)
    - [HR Admin Only](#hr-admin-only)
  - [Employee Directory Enhancements (`/employees`)](#employee-directory-enhancements-employees)
  - [CRUD Entity Form Standard](#crud-entity-form-standard)
  - [Click-to-Edit](#click-to-edit)
  - [Panel Features](#panel-features)
  - [Organisation Section](#organisation-section)
  - [ERD Updates](#erd-updates)
- [Acceptance Criteria -- API](#acceptance-criteria-api)
- [Acceptance Criteria -- WhatsApp](#acceptance-criteria-whatsapp)
  - [WhatsApp Session Management](#whatsapp-session-management)
  - [Notifications](#notifications)
- [Bugs & Issues](#bugs-issues)
- [Task Status](#task-status)

---

## Test Matrix
[^ toc](#table-of-contents)

### Automated Tests (50 tests across 4 projects)
[^ toc](#table-of-contents)

Run all tests: `dotnet test` from the solution root.

#### Domain Tests (21 tests)
[^ toc](#table-of-contents)

| Test | What it verifies | Status |
|------|-----------------|--------|
| `EmployeeTests.New_employee_has_default_role_Employee` | New employees default to Employee role | Pass |
| `EmployeeTests.Employee_can_have_multiple_roles_via_flags` | Flags enum supports Manager + Employee combo | Pass |
| `EmployeeTests.Employee_default_preferred_channel_is_Web` | Default channel is Web, not WhatsApp | Pass |
| `EmployeeTests.Employee_soft_delete_sets_IsDeleted_and_DeletedAt` | Soft delete sets both flags | Pass |
| `EmployeeTests.Employee_FullName_returns_first_and_last` | FullName computed property works | Pass |
| `GoalTests.New_goal_defaults_to_Draft_status` | Goals start as Draft | Pass |
| `GoalTests.Goal_progress_calculated_from_key_results` | Progress = average of key result percentages | Pass |
| `GoalTests.Goal_with_no_key_results_uses_manual_progress` | Falls back to manual % when no KRs | Pass |
| `GoalTests.Goal_defaults_to_Individual_type` | Default goal type is Individual | Pass |
| `KeyResultTests.Progress_percentage_calculated_correctly` | 50/200 = 25% | Pass |
| `KeyResultTests.Progress_capped_at_100_percent` | 15/10 returns 100%, not 150% | Pass |
| `KeyResultTests.Zero_target_returns_zero_progress` | Division by zero handled gracefully | Pass |
| `ConversationSessionTests.New_session_defaults_to_Active` | New sessions start with Active status | Pass |
| `ConversationSessionTests.IsExpired_returns_true_after_timeout` | Session expiry detected after inactivity window | Pass |
| `ConversationSessionTests.IsExpired_returns_false_within_timeout` | Active session not falsely expired | Pass |
| `ConversationSessionTests.Expire_sets_status_and_clears_flow` | Expire method sets Expired status and clears current flow | Pass |
| `NotificationTests.New_notification_defaults_to_Pending` | New notifications start as Pending | Pass |
| `NotificationTests.CanRetry_true_when_failed_under_max` | Failed notification with retries remaining is retryable | Pass |
| `NotificationTests.CanRetry_false_when_max_retries_exceeded` | Notification at max retries is not retryable | Pass |
| `NotificationTests.MarkFailed_increments_retry_count` | Each failure increments the retry counter | Pass |
| `NotificationTests.MarkSent_sets_status_and_timestamp` | MarkSent updates status to Sent with timestamp | Pass |

#### Application Tests (13 tests)
[^ toc](#table-of-contents)

| Test | What it verifies | Status |
|------|-----------------|--------|
| `CreateGoalCommandTests.Creates_goal_with_key_results` | Goal + child KRs created in one command | Pass |
| `CreateGoalCommandTests.Throws_when_employee_not_found` | Can't create goal for nonexistent employee | Pass |
| `UpdateGoalProgressCommandTests.Updates_manual_progress` | Manual progress slider persists | Pass |
| `UpdateGoalProgressCommandTests.Updates_key_result_current_value` | KR progress update flows through | Pass |
| `SyncEngineTests.Creates_new_employee_when_SageId_not_found` | New Sage employee -> create in PMS | Pass |
| `SyncEngineTests.Updates_existing_employee_when_data_changed` | Changed Sage data -> update PMS employee | Pass |
| `SyncEngineTests.Deactivates_employee_missing_from_source` | Employee gone from Sage -> soft delete | Pass |
| `GetOrganogramQueryHandlerTests.Handle_ReturnsEmployeeAndDepartmentNodes` | Organogram returns both employee and department nodes with correct parent links | Pass |
| `GetOrganogramQueryHandlerTests.Handle_SetsIsDepartmentHead_WhenEmployeeIsHead` | Department head flag set correctly from Department.HeadId | Pass |
| `PinAuthServiceTests.HashPin_produces_different_hashes_for_same_pin` | Salt ensures unique hashes per call | Pass |
| `PinAuthServiceTests.VerifyPin_returns_true_for_correct_pin` | Correct PIN validates against stored hash | Pass |
| `PinAuthServiceTests.VerifyPin_returns_false_for_wrong_pin` | Wrong PIN rejected | Pass |
| `PinAuthServiceTests.VerifyPin_returns_false_for_malformed_hash` | Malformed hash handled gracefully | Pass |

#### Infrastructure Tests (14 tests)
[^ toc](#table-of-contents)

| Test | What it verifies | Status |
|------|-----------------|--------|
| `RepositoryTests.AddAsync_persists_entity` | Entity saved and retrievable by ID | Pass |
| `RepositoryTests.FindAsync_filters_correctly` | Predicate filtering works (e.g., find managers) | Pass |
| `RepositoryTests.Soft_deleted_entities_are_filtered_by_default` | Global query filter excludes deleted entities | Pass |
| `ExcelSyncProviderTests.Reads_employees_from_Excel` | ClosedXML parses employee rows correctly | Pass |
| `ExcelSyncProviderTests.Reads_departments_from_Excel` | ClosedXML parses department rows correctly | Pass |
| `ExcelSyncProviderTests.Throws_on_missing_required_columns` | Bad Excel files rejected with clear error | Pass |
| `GoalDeadlineReminderJobTests.Creates_reminder_for_goals_due_in_7_days` | Reminder created for goals approaching deadline | Pass |
| `GoalDeadlineReminderJobTests.Does_not_create_duplicate_reminders` | Existing reminder prevents duplicate creation | Pass |
| `GoalDeadlineReminderJobTests.Does_not_create_reminder_for_goals_due_beyond_7_days` | Goals with distant deadlines are ignored | Pass |
| `NotificationDispatchJobTests.Dispatches_pending_notifications` | Pending notifications are dispatched to WhatsApp | Pass |
| `NotificationDispatchJobTests.Ignores_already_sent_notifications` | Already-sent notifications are not re-dispatched | Pass |
| `SessionExpiryJobTests.Expires_sessions_inactive_for_30_minutes` | Idle sessions auto-expired after 30 min | Pass |
| `SessionExpiryJobTests.Does_not_expire_recently_active_sessions` | Active sessions left alone | Pass |
| `SessionExpiryJobTests.Does_not_expire_already_completed_sessions` | Completed sessions not re-expired | Pass |

#### API Integration Tests (2 tests)
[^ toc](#table-of-contents)

| Test | What it verifies | Status |
|------|-----------------|--------|
| `GoalsControllerTests.Create_goal_returns_201` | POST /api/v1/goals -> 201 Created | Pass |
| `GoalsControllerTests.Get_nonexistent_goal_returns_404` | GET /api/v1/goals/{bad-id} -> 404 | Pass |

### Test Gaps (not yet covered)
[^ toc](#table-of-contents)

| Area | What's missing | Priority |
|------|---------------|----------|
| API integration | Employee, Department, Sync, Auth controller tests | High |
| Validation | FluentValidation rules (CreateGoalValidator) not tested | Medium |
| Frontend (bUnit) | No Blazor component tests for any page | Low (manual testing first) |
| Auth | JWT token generation/validation not tested | High |
| Audit | AuditLogger behaviour not tested | Medium |

> **Resolved gaps:** WhatsApp tests (ConversationEngine, flows, PinAuthService) are now covered by Tasks 16 and 19. Hangfire job tests (notification dispatch, goal reminders, session expiry) are covered by Task 18.

---

## Acceptance Criteria -- Web App
[^ toc](#table-of-contents)

### Dashboard (`/`)
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| D1 | See KPI cards: Active Goals, Pending Reviews, Feedback Given, Action Items | Pass | |
| D2 | Cards show placeholder values (data wiring comes in later phases) | Fail | Shows dashes (--) instead of meaningful placeholder values |

### Goals (`/goals`, `/goals/new`, `/goals/{id}`, `/goals/{id}/edit`)
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| G1 | View a table of all goals with status, type, progress %, and due date | Pass | |
| G2 | Create a new goal with title, description, type, weight, due date, and key results | Pass | Fixed by auth guard (BUG-2) |
| G3 | Edit an existing goal's fields | Pass | |
| G4 | Update goal progress via manual slider or key result current values | Pass | |
| G5 | Delete a goal with confirmation dialog | Pass | |
| G6 | New goals default to Draft status | Pass | |
| G7 | Logged-in user only sees goals scoped to them (own goals, or direct reports if manager) | Fail | BUG-3: all goals visible to all users |

### Authentication & Authorization (`/login`, app bar)
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| AA1 | Login with email returns JWT with role claims | Pass | |
| AA2 | Role chips displayed in app bar showing current roles | Pass | |
| AA3 | Clicking a role chip switches active role -- UI re-renders with that role's permissions | Pass | |
| AA4 | Active role persists across page reloads (sessionStorage) | Pass | |
| AA5 | Clicking active chip again deactivates -- returns to all-roles mode | Pass | |
| AA6 | HR Admin role enables Sage field editing with override warning | Pass | |
| AA7 | Employee can edit own PhoneNumber and PreferredChannel (Self role) | Pass | |
| AA8 | Non-HR-Admin sees Sage fields as read-only with "Synced from Sage" label | Pass | |

### CRUD Form Components
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| FC1 | EntitySelector shows clickable link in view mode | Not tested | |
| FC2 | EntitySelector shows MudAutocomplete with rich preview in edit mode | Not tested | |
| FC3 | EntitySelector Sage override shows amber warning for HR Admin | Not tested | |
| FC4 | RelatedCollection shows expandable section with count badge, collapsed by default | Not tested | |
| FC5 | InlineChildEditor shows editable table with add/delete in edit mode | Not tested | |
| FC6 | InlineChildEditor per-column IsReadOnly respected (Goal KeyResults status-dependent) | Not tested | |
| FC7 | LinkableCollection shows search bar to link existing entities in edit mode | Not tested | |
| FC8 | LinkableCollection shows X button to unlink entities | Not tested | |
| FC9 | LinkableCollection respects role access (HR Admin for Sage-owned FKs) | Not tested | |

### GoalList Standard Grid (`/goals`)
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| GL1 | Search across title, employee, status, type | Not tested | |
| GL2 | Excel-style column filters on Status, Type, Employee | Not tested | |
| GL3 | Sortable columns | Not tested | |
| GL4 | Pagination (25 default, 10/25/50/100) | Not tested | |
| GL5 | Dense/comfortable toggle | Not tested | |
| GL6 | CSV export | Not tested | |
| GL7 | Quick actions (view, edit, delete) | Not tested | |
| GL8 | Progress bars with color coding | Not tested | |
| GL9 | Status defaults to no filter (was Active, removed for clarity) | Pass | Default removed -- all goals shown on load |
| GL10 | Row click navigates to goal detail | Not tested | |

### Form Refactors
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| FR1 | Employee form uses .pms-form styling with compact two-column grid | Not tested | |
| FR2 | Employee Manager/Department show EntitySelector (HR Admin editable, others read-only) | Not tested | |
| FR3 | Employee DirectReports uses LinkableCollection (HR Admin can link/unlink) | Not tested | |
| FR4 | Employee Goals uses LinkableCollection | Not tested | |
| FR5 | Department Head uses EntitySelector with search (replaced MudSelect) | Not tested | |
| FR6 | Department Employees uses LinkableCollection (HR Admin) | Not tested | |
| FR7 | Goal ParentGoal visible and editable in Draft (was hidden) | Not tested | |
| FR8 | Goal KeyResults use InlineChildEditor | Not tested | |
| FR9 | Goal ChildGoals visible as RelatedCollection (was hidden) | Not tested | |
| FR10 | All Sage fields show "Synced from Sage" label consistently in view and edit modes | Not tested | |
| FR11 | Embedded mode works for Employee and Department (organogram panel) | Not tested | |

### Employee Directory (`/employees`, `/employees/{id}`)
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| E1 | View a searchable table of all active employees | Not tested | |
| E2 | See employee detail with Sage-synced fields (read-only) and PMS-owned fields (editable) | Not tested | |
| E3 | Edit PMS-owned fields: Role (multi-select), Phone, Preferred Channel | Not tested | |
| E4 | See employee's direct reports and goal summary | Not tested | |

### Departments (`/departments`, `/departments/{id}`)
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| DEP1 | View department tree on left, selected department detail on right | Not tested | |
| DEP2 | See department employees and head assignment | Not tested | |
| DEP3 | Edit department head assignment | Not tested | |

### Data Sync (`/admin/sync`)
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| S1 | **PMS Bulk Edit:** Export current employees as Excel, re-upload with changes, preview diff, apply | Not tested | |
| S2 | **Sage Import:** Upload Sage Excel export, preview creates/updates/deactivations, apply | Not tested | |
| S3 | View sync history with timestamps and change counts | Not tested | |
| S4 | Auto-detect file type (Sage vs PMS Bulk Edit) on upload | Not tested | |

### Login (`/login`)
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| L1 | Enter email, receive JWT token, stored in localStorage | Pass | Tested with lerato.khumalo@company.co.za |
| L2 | Auth token attached to all subsequent API requests | Pass | App loads after login |

### Navigation
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| N1 | Sidebar shows grouped links: Dashboard, Goals, Directory, Data Sync | Not tested | |
| N2 | Role-based filtering: non-admin users don't see Admin section | Not tested | |

### Organogram (`/organogram`)
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| O1 | Organogram page loads and renders unified department/employee tree (d3-flextree) | Not tested | |
| O2 | Department cards show black background (#000000), gray border, AccountTree icon, name, head, headcount, sub-dept count | Not tested | |
| O3 | Employee cards show dark background (#1c2333), blue header (#3b82f6), name, title, direct reports count | Not tested | |
| O4 | Department heads have a Crown icon; regular employees have a People icon | Not tested | |
| O5 | Search bar finds employees and departments, zooms to selected result | Not tested | |
| O6 | Search results formatted: employees as "Name -- Title (Department)", departments as "Name (N employees)" | Not tested | |
| O7 | Breadcrumb trail accumulates on drill-down, clicking breadcrumb navigates back to that level | Not tested | |
| O8 | Click on node selects it (highlight border) and opens collapsible right detail panel | Not tested | |
| O9 | Detail panel embeds EmployeeDetail or DepartmentDetail form with in-place editing (Embedded=true) | Not tested | |
| O10 | Detail panel auto-opens on select, collapses on deselect or close button | Not tested | |
| O11 | Focus drill-down (magnifier icon) filters tree to node's subtree with accumulating breadcrumbs | Not tested | |
| O12 | Expand hierarchy (tree icon) recursively expands all children from the clicked node | Not tested | |
| O13 | Floating action icons (magnifier + expand) appear outside each node card | Not tested | |
| O14 | Organogram link appears in sidebar under Organisation group (with Directory; no Departments entry) | Not tested | |
| O15 | My Team widget on Dashboard links to /organogram | Not tested | |
| O16 | Loading state shows spinner while data loads | Not tested | |
| O17 | Error state shows alert with retry button when API fails | Not tested | |
| O18 | Chart is pannable and zoomable (mouse drag + scroll wheel) | Not tested | |
| O19 | Chart has white background with dark/thick connection lines (#4b5563, 2px) | Not tested | |
| O20 | Compact mode enabled for narrower subtrees | Not tested | |
| O21 | ResizeObserver handles chart resizing when detail panel opens/closes | Not tested | |
| O22 | Navigate to /organogram?highlight={id} auto-selects, expands ancestors, and centers on the employee | Not tested | |
| O23 | Three hover action icons appear above card on mouse hover (magnifier, tree, chevron) | Not tested | |
| O24 | Magnifier icon drills down to subtree with breadcrumb accumulation | Not tested | |
| O25 | Tree icon recursively expands full hierarchy + auto-fits | Not tested | |
| O26 | Chevron icon toggles next level (expand/collapse one level) | Not tested | |
| O27 | Double-click on card toggles next level | Not tested | |
| O28 | Selection shows amber background glow behind card (not overlay on top) | Not tested | |
| O29 | Works in Safari -- no foreignObject positioning bugs on click, select, expand | Not tested | |
| O30 | Works in Chrome -- all features functional | Not tested | |

#### HR Admin Only
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| OA1 | HR Admin can reassign manager and move department via detail panel or drag-and-drop | Not tested | |
| OA2 | "Reassign Manager" opens dialog with employee picker and Sage override warning | Not tested | |
| OA3 | "Move to Department" opens dialog with department picker and Sage override warning | Not tested | |
| OA4 | Drag-and-drop enabled for HR Admin (disabled for other roles) | Not tested | |
| OA5 | Successful reassignment refreshes the chart | Not tested | |

### Employee Directory Enhancements (`/employees`)
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| ED1 | Excel-style column filters on Department, Role, Channel, Status | Not tested | |
| ED2 | Sortable columns (click header to sort ascending/descending) | Not tested | |
| ED3 | Pagination with 25 default, options 10/25/50/100 | Not tested | |
| ED4 | Avatar initials column with consistent colours | Not tested | |
| ED5 | Manager column showing reporting line | Not tested | |
| ED6 | Channel indicator (Web/WhatsApp icons) | Not tested | |
| ED7 | Quick actions: View Profile, View Goals, View in Organogram | Not tested | |
| ED8 | CSV export of filtered results | Not tested | |
| ED9 | Dense/comfortable toggle | Not tested | |
| ED10 | Search across name, email, title, department, role | Not tested | |
| ED11 | Status defaults to Active filter | Not tested | |
| ED12 | "View in Organogram" navigates to /organogram?highlight={id} and highlights the employee | Not tested | |

### CRUD Entity Form Standard
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| FS1 | All entity forms use .pms-form CSS class with compact two-column grid layout | Not tested | |
| FS2 | Field labels use 11px uppercase gray style consistently | Not tested | |
| FS3 | Section dividers and headers follow standard styling | Not tested | |
| FS4 | EntitySelector shows clickable link in view mode, MudAutocomplete with rich preview in edit mode | Not tested | |
| FS5 | EntitySelector search fires after 2+ characters with debounce | Not tested | |
| FS6 | Sage-owned fields show "Synced from Sage" label for non-HR-Admin, editable with warning for HR Admin | Not tested | |
| FS7 | RelatedCollection shows count badge, collapsed by default, expands to clickable list | Not tested | |
| FS8 | InlineChildEditor shows editable table with add/delete in edit mode, read-only in view mode | Not tested | |
| FS9 | Goal.ParentGoal visible and editable in Draft status (was hidden) | Not tested | |
| FS10 | Goal.ChildGoals visible as RelatedCollection (was hidden) | Not tested | |
| FS11 | Department Head uses EntitySelector with search (replaces MudSelect dropdown) | Not tested | |
| FS12 | KeyResults use InlineChildEditor with per-column IsReadOnly for status-dependent editability | Not tested | |

### Click-to-Edit
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| CE1 | In view mode, no dashed underlines or edit affordances visible | Not tested | |
| CE2 | In edit mode, editable fields show dashed underline | Not tested | |
| CE3 | Hovering editable field shows pencil icon + blue background | Not tested | |
| CE4 | Clicking editable field transforms to inline input | Not tested | |
| CE5 | X button or Escape cancels inline edit | Not tested | |
| CE6 | Tab key moves to next editable field | Not tested | |
| CE7 | Modified fields show dirty indicator | Not tested | |
| CE8 | Save button persists all dirty fields in one API call | Not tested | |

### Panel Features
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| PF1 | Draggable splitter resizes detail panel (400-800px) | Not tested | |
| PF2 | Pin toggle keeps panel open on chart clicks when pinned | Not tested | |
| PF3 | Unpinned panel auto-retracts on chart background click | Not tested | |
| PF4 | Panel width persisted in localStorage when pinned | Not tested | |

### Organisation Section
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| OS1 | Sentence flow: "Title (job title) in Department (department) reports to Manager (manager)" | Not tested | |
| OS2 | Sage fields show amber info tooltip instead of text labels | Not tested | |
| OS3 | Department head warning dialog when moving head to different department | Not tested | |

### ERD Updates
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| ERD1 | Sage-synced fields marked with <<sage>> stereotype in amber on ERD | Not tested | |
| ERD2 | Minimap viewport navigator in bottom-right corner | Not tested | |
| ERD3 | Minimap supports drag viewport, click-to-navigate, scroll-to-zoom | Not tested | |

---

## Acceptance Criteria -- API
[^ toc](#table-of-contents)

| # | Endpoint | Criteria | Status | Notes |
|---|----------|---------|--------|-------|
| A1 | `POST /api/v1/auth/login` | Valid email -> 200 + JWT; invalid -> 401 | Not tested | |
| A2 | `GET /api/v1/goals` | Returns all non-deleted goals with employee name and KR count | Not tested | |
| A3 | `POST /api/v1/goals` | Creates goal + KRs -> 201; missing employee -> 400 | Not tested | |
| A4 | `GET /api/v1/goals/{id}` | Returns goal detail with KRs; not found -> 404 | Not tested | |
| A5 | `PUT /api/v1/goals/{id}` | Updates fields -> 204; not found -> 404 | Not tested | |
| A6 | `PUT /api/v1/goals/{id}/progress` | Updates manual % or KR values -> 204 | Not tested | |
| A7 | `DELETE /api/v1/goals/{id}` | Soft deletes -> 204 | Not tested | |
| A8 | `GET /api/v1/employees` | Returns all active employees with department info | Not tested | |
| A9 | `GET /api/v1/employees/{id}` | Returns employee detail with direct reports + goal count | Not tested | |
| A10 | `PUT /api/v1/employees/{id}` | Updates PMS-owned fields only -> 204 | Not tested | |
| A11 | `GET /api/v1/departments` | Returns flat department list with head/employee counts | Not tested | |
| A12 | `GET /api/v1/departments/{id}` | Returns department with employees + hierarchy | Not tested | |
| A13 | `PUT /api/v1/departments/{id}` | Updates head assignment -> 204 | Not tested | |
| A14 | `GET /api/v1/sync/summary` | Returns employee/dept counts + last sync timestamp | Not tested | |
| A15 | `GET /api/v1/sync/export` | Downloads Excel with current PMS employee data | Not tested | |
| A16 | `POST /api/v1/sync/preview` | Returns change preview without applying | Not tested | |
| A17 | `POST /api/v1/sync/upload` | Applies sync, records history -> 200 + result counts | Not tested | |
| A18 | `GET /api/v1/sync/history` | Paginated sync history | Not tested | |
| A19 | `GET /api/v1/organogram` | Returns flat list of employee + department nodes with parent links, headcount, head flags | Not tested | |

---

## Acceptance Criteria -- WhatsApp
[^ toc](#table-of-contents)

| # | Flow | Criteria | Status | Notes |
|---|------|---------|--------|-------|
| W1 | Main Menu | Any message -> shows options: 1. Goals, 2. Reviews, 3. Feedback | Not tested | |
| W2 | Goal Progress | "1" from menu -> lists user's goals with progress % | Not tested | |
| W3 | PIN Auth | Phone number + 4-digit PIN -> authenticates employee | Not tested | |
| W4 | Webhook verification | WhatsApp Cloud API challenge/response handshake works | Not tested | |

### WhatsApp Session Management
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| WS1 | WhatsApp messages create/resume a ConversationSession | Not tested | |
| WS2 | Sessions expire after 30 minutes of inactivity | Not tested | |
| WS3 | All WhatsApp messages logged to MessageLog | Not tested | |
| WS4 | First-time WhatsApp user prompted to set up PIN | Not tested | |
| WS5 | PIN required for sensitive actions (viewing goals, updating progress) | Not tested | |
| WS6 | Rate limiting on PIN attempts (lock after 3 failures for 15 minutes) | Not tested | |

### Notifications
[^ toc](#table-of-contents)

| # | Criteria | Status | Notes |
|---|---------|--------|-------|
| NT1 | Goal deadline reminder notification created 7 days before due date | Not tested | |
| NT2 | Notifications dispatched via WhatsApp for WhatsApp-preferred employees | Not tested | |
| NT3 | Failed notifications retried up to 3 times | Not tested | |
| NT4 | Notification status tracked (Pending -> Sent -> Delivered or Failed) | Not tested | |

---

## Bugs & Issues
[^ toc](#table-of-contents)

_No bugs reported yet. When testing, describe what you tried and what happened -- Claude will log issues here._

| # | Area | Description | Severity | Status | Fix commit |
|---|------|------------|----------|--------|------------|
| BUG-1 | Dashboard | KPI cards show em-dashes instead of placeholder values like "0" or "N/A" | Low | Closed (by design) | |
| BUG-2 | Goals | Creating a goal returns 400 Bad Request -- toaster shows "failed to create goal" | High | Fixed | Auth guard added -- unauthenticated users now redirected to /login |
| BUG-3 | Goals | Goal list shows all goals regardless of logged-in user -- no per-user filtering | Medium | Open | Root cause: no [Authorize] on API, no user scoping in ListGoalsQuery |
| BUG-4 | Goals | After successful goal creation, form stays open instead of navigating to the goal list | Low | Fixed | Now uses Nav.NavigateTo("/goals", forceLoad: true) |
| BUG-5 | Goals | Goal weight not sent in update PUT request -- weight edits silently dropped | High | Open | UpdateGoalCommand payload omits Weight field |
| BUG-6 | Goals | GoalType filter shows "Department"/"Company" instead of "Team"/"Organization" -- filters never match | Medium | Open | GoalList.razor line 179: _allTypes mismatch with GoalType enum |
| BUG-7 | API | No [Authorize] attribute on any controller -- all endpoints unprotected | High | Open | All controllers accept unauthenticated requests |
| BUG-8 | Goals | No server-side goal status transition validation -- any status to any status allowed | High | Open | UpdateGoalCommand sets status directly with no state machine |
| BUG-9 | Goals | No server-side field editability enforcement by goal status | Medium | Open | API allows changing Title/Description/Type on Active/Completed goals |
| BUG-10 | Validation | FluentValidation not wired into pipeline -- CreateGoalValidator never invoked | Medium | Open | Validator exists but no ValidationFilter in middleware |
| BUG-11 | Audit | Audit logging not functional -- no SaveChanges interceptor captures changes | Medium | Open | IAuditLogger exists but never called from change tracking |
| BUG-12 | Goals | ListTeamGoals query handler exists but has no API endpoint | Low | Open | Manager team goals view not accessible via API |
| BUG-13 | Validation | Goal title max 300 in validator but spec says 200; weight min 1 but spec says 0 | Low | Open | CreateGoalValidator deviations from spec |
| BUG-14 | Navigation | Departments missing from sidebar nav -- accessible via URL only | Low | Open | NavMenu.razor omits Departments under Organisation |

---

## Task Status
[^ toc](#table-of-contents)

| Task | Description | Status |
|------|------------|--------|
| 1 | Solution Scaffold & Docker Compose | Done |
| 2 | Domain Layer -- Base Entity, Enums, Employee & Department | Done |
| 3 | Infrastructure -- EF Core DbContext & Migrations | Done |
| 4 | Domain -- Goal & KeyResult Entities | Done |
| 5 | Application Layer -- Goal Use Cases | Done |
| 6 | Application Layer -- Sync Engine | Done |
| 7 | Infrastructure -- Excel Sync Provider | Done |
| 8 | Infrastructure -- JWT Auth & DI Registration | Done |
| 9 | API Layer -- Controllers & Startup | Done |
| 10 | Blazor WASM Frontend -- Layout & Goal Pages | Done |
| 11 | Admin -- Excel Sync Upload Page | Done |
| 12 | End-to-End Verification & Seed Data | Done |
| 13 | Final Verification & Cleanup | Done |
| 14 | WhatsApp Webhook & Conversation Engine | Done |
| 15 | Background Job Engine (Hangfire) | Done |
| 16 | Domain -- ConversationSession & MessageLog Entities | Done |
| 17 | Domain -- Notification Entity & Infrastructure | Done |
| 18 | Hangfire Jobs -- Notifications, Goal Reminders, Session Expiry | Done |
| 19 | WhatsApp -- Complete Auth Flow & Session Management | Done |
| 20 | Organogram -- DTO + Query Handler + Tests | Done |
| 21 | Organogram -- API Endpoint | Done |
| 22 | Organogram -- JS Interop Layer (d3-org-chart) | Done |
| 23 | Organogram -- Blazor Client Models | Done |
| 24 | Organogram -- PmsOrganogram Wrapper Component | Done |
| 25 | Organogram -- Page (search, breadcrumbs, context menu, HR Admin dialogs) | Done |
| 26 | Organogram -- Navigation Integration | Done |
| 27 | Organogram -- Dashboard Widget | Done |
| 28 | Organogram -- d3-flextree + unified department/employee tree | Done |
| 29 | Organogram -- Focus drill-down with accumulating breadcrumbs | Done |
| 30 | Organogram -- Collapsible detail panel with embedded entity forms | Done |
| 31 | Organogram -- Node icons, selection highlight, floating action buttons | Done |
| 32 | Organogram -- In-place editing (Embedded parameter on detail forms) | Done |
| 33 | Organogram -- Colour palette customisation | Done |
| 34 | Employee Directory -- Grid enhancements (filters, sorting, pagination, avatars, actions, export) | Done |
| 35 | Employee Directory -- Excel-style column filters + organogram highlight navigation | Done |
| 36 | Organogram -- Safari compatibility fixes (foreignObject rule, SVG overlays, zoom-based centering) | Done |
| 37 | Organogram -- SVG hover action icons (three icons, hidden built-in button, double-click) | Done |
| 38 | CRUD Form Standard -- CSS + EntitySelector + RelatedCollection + InlineChildEditor | Done |
| 39 | CRUD Form Standard -- API search enhancements + model updates | Done |
| 40 | CRUD Form Standard -- Refactor Employee/Department/Goal forms | Done |
| 41 | ERD -- Sage field indicators + minimap navigator | Done |
| 42 | Auth wiring -- JWT role claims + app bar role chips | Done |
| 43 | Role switching -- active role toggle with sessionStorage persistence | Done |
| 44 | GoalList upgrade -- standard grid with filters, sorting, pagination, export | Done |
| 45 | LinkableCollection -- search + link/unlink for related entities | Done |
| 46 | Form refactors -- Employee/Department/Goal forms with CRUD components | Done |

**Additional work completed beyond plan:**
- Employee Directory + Detail pages (full CRUD)
- Department List + Detail pages (tree view + head assignment)
- Role-based sidebar navigation filtering
- PMS Bulk Edit workflow (export -> edit -> re-import)
- Sync preview with change detection
- Sync history tracking
