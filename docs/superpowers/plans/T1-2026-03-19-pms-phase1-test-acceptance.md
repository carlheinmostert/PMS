# Phase 1: Test Matrix & Acceptance Criteria

> **Companion to:** [Phase 1 Implementation Plan](P1-2026-03-19-pms-phase1-foundation-goals.md)
>
> This document tracks what we're testing, what "done" looks like, and the current pass/fail status of each item. Update this document as you test -- just tell Claude what you tried and what happened.

---

## Table of Contents

- [Test Matrix](#test-matrix)
  - [Automated Tests (228 tests across 6 projects)](#automated-tests-228-tests-across-6-projects)
    - [Domain Tests (21 tests)](#domain-tests-21-tests)
    - [Application Tests (13 tests)](#application-tests-13-tests)
    - [Infrastructure Tests (14 tests)](#infrastructure-tests-14-tests)
    - [API Integration Tests (2 tests)](#api-integration-tests-2-tests)
    - [Frontend Component Tests -- bUnit (38 tests)](#frontend-component-tests-bunit-38-tests)
    - [End-to-End Tests -- Playwright (140 tests)](#end-to-end-tests-playwright-140-tests)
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
- [Acceptance Criteria -- Import Engine](#acceptance-criteria-import-engine)
  - [Unified Import Engine (round-trip)](#unified-import-engine-round-trip)
  - [Excel Export UX](#excel-export-ux)
  - [FK Resolution](#fk-resolution)
  - [Record Matching](#record-matching)
  - [Deactivation & Reactivation](#deactivation--reactivation)
  - [Import Preview](#import-preview)
- [Acceptance Criteria -- API](#acceptance-criteria-api)
- [Acceptance Criteria -- WhatsApp](#acceptance-criteria-whatsapp)
  - [WhatsApp Conversation Flows](#whatsapp-conversation-flows)
  - [WhatsApp Session Management](#whatsapp-session-management)
  - [Notifications](#notifications)
- [Bugs & Issues](#bugs-issues)
- [Task Status](#task-status)

---

## Test Matrix
[^ toc](#table-of-contents)

### Automated Tests (228 tests across 6 projects)
[^ toc](#table-of-contents)

Run all tests: `dotnet test` from the solution root.

#### Domain Tests (21 tests)
[^ toc](#table-of-contents)

| Test | What it verifies | Status | Build |
|------|-----------------|--------|-------|
| `EmployeeTests.New_employee_has_default_role_Employee` | New employees default to Employee role | Not tested | |
| `EmployeeTests.Employee_can_have_multiple_roles_via_flags` | Flags enum supports Manager + Employee combo | Not tested | |
| `EmployeeTests.Employee_default_preferred_channel_is_Web` | Default channel is Web, not WhatsApp | Not tested | |
| `EmployeeTests.Employee_soft_delete_sets_IsDeleted_and_DeletedAt` | Soft delete sets both flags | Not tested | |
| `EmployeeTests.Employee_FullName_returns_first_and_last` | FullName computed property works | Not tested | |
| `GoalTests.New_goal_defaults_to_Draft_status` | Goals start as Draft | Not tested | |
| `GoalTests.Goal_progress_calculated_from_key_results` | Progress = average of key result percentages | Not tested | |
| `GoalTests.Goal_with_no_key_results_uses_manual_progress` | Falls back to manual % when no KRs | Not tested | |
| `GoalTests.Goal_defaults_to_Individual_type` | Default goal type is Individual | Not tested | |
| `KeyResultTests.Progress_percentage_calculated_correctly` | 50/200 = 25% | Not tested | |
| `KeyResultTests.Progress_capped_at_100_percent` | 15/10 returns 100%, not 150% | Not tested | |
| `KeyResultTests.Zero_target_returns_zero_progress` | Division by zero handled gracefully | Not tested | |
| `ConversationSessionTests.New_session_defaults_to_Active` | New sessions start with Active status | Not tested | |
| `ConversationSessionTests.IsExpired_returns_true_after_timeout` | Session expiry detected after inactivity window | Not tested | |
| `ConversationSessionTests.IsExpired_returns_false_within_timeout` | Active session not falsely expired | Not tested | |
| `ConversationSessionTests.Expire_sets_status_and_clears_flow` | Expire method sets Expired status and clears current flow | Not tested | |
| `NotificationTests.New_notification_defaults_to_Pending` | New notifications start as Pending | Not tested | |
| `NotificationTests.CanRetry_true_when_failed_under_max` | Failed notification with retries remaining is retryable | Not tested | |
| `NotificationTests.CanRetry_false_when_max_retries_exceeded` | Notification at max retries is not retryable | Not tested | |
| `NotificationTests.MarkFailed_increments_retry_count` | Each failure increments the retry counter | Not tested | |
| `NotificationTests.MarkSent_sets_status_and_timestamp` | MarkSent updates status to Sent with timestamp | Not tested | |

#### Application Tests (13 tests)
[^ toc](#table-of-contents)

| Test | What it verifies | Status | Build |
|------|-----------------|--------|-------|
| `CreateGoalCommandTests.Creates_goal_with_key_results` | Goal + child KRs created in one command | Not tested | |
| `CreateGoalCommandTests.Throws_when_employee_not_found` | Can't create goal for nonexistent employee | Not tested | |
| `UpdateGoalProgressCommandTests.Updates_manual_progress` | Manual progress slider persists | Not tested | |
| `UpdateGoalProgressCommandTests.Updates_key_result_current_value` | KR progress update flows through | Not tested | |
| `SyncEngineTests.Creates_new_employee_when_SageId_not_found` | New Sage employee -> create in PMS | Not tested | |
| `SyncEngineTests.Updates_existing_employee_when_data_changed` | Changed Sage data -> update PMS employee | Not tested | |
| `SyncEngineTests.Deactivates_employee_missing_from_source` | Employee gone from Sage -> soft delete | Not tested | |
| `GetOrganogramQueryHandlerTests.Handle_ReturnsEmployeeAndDepartmentNodes` | Organogram returns both employee and department nodes with correct parent links | Not tested | |
| `GetOrganogramQueryHandlerTests.Handle_SetsIsDepartmentHead_WhenEmployeeIsHead` | Department head flag set correctly from Department.HeadId | Not tested | |
| `PinAuthServiceTests.HashPin_produces_different_hashes_for_same_pin` | Salt ensures unique hashes per call | Not tested | |
| `PinAuthServiceTests.VerifyPin_returns_true_for_correct_pin` | Correct PIN validates against stored hash | Not tested | |
| `PinAuthServiceTests.VerifyPin_returns_false_for_wrong_pin` | Wrong PIN rejected | Not tested | |
| `PinAuthServiceTests.VerifyPin_returns_false_for_malformed_hash` | Malformed hash handled gracefully | Not tested | |

#### Infrastructure Tests (14 tests)
[^ toc](#table-of-contents)

| Test | What it verifies | Status | Build |
|------|-----------------|--------|-------|
| `RepositoryTests.AddAsync_persists_entity` | Entity saved and retrievable by ID | Not tested | |
| `RepositoryTests.FindAsync_filters_correctly` | Predicate filtering works (e.g., find managers) | Not tested | |
| `RepositoryTests.Soft_deleted_entities_are_filtered_by_default` | Global query filter excludes deleted entities | Not tested | |
| `ExcelSyncProviderTests.Reads_employees_from_Excel` | ClosedXML parses employee rows correctly | Not tested | |
| `ExcelSyncProviderTests.Reads_departments_from_Excel` | ClosedXML parses department rows correctly | Not tested | |
| `ExcelSyncProviderTests.Throws_on_missing_required_columns` | Bad Excel files rejected with clear error | Not tested | |
| `GoalDeadlineReminderJobTests.Creates_reminder_for_goals_due_in_7_days` | Reminder created for goals approaching deadline | Not tested | |
| `GoalDeadlineReminderJobTests.Does_not_create_duplicate_reminders` | Existing reminder prevents duplicate creation | Not tested | |
| `GoalDeadlineReminderJobTests.Does_not_create_reminder_for_goals_due_beyond_7_days` | Goals with distant deadlines are ignored | Not tested | |
| `NotificationDispatchJobTests.Dispatches_pending_notifications` | Pending notifications are dispatched to WhatsApp | Not tested | |
| `NotificationDispatchJobTests.Ignores_already_sent_notifications` | Already-sent notifications are not re-dispatched | Not tested | |
| `SessionExpiryJobTests.Expires_sessions_inactive_for_30_minutes` | Idle sessions auto-expired after 30 min | Not tested | |
| `SessionExpiryJobTests.Does_not_expire_recently_active_sessions` | Active sessions left alone | Not tested | |
| `SessionExpiryJobTests.Does_not_expire_already_completed_sessions` | Completed sessions not re-expired | Not tested | |

#### API Integration Tests (2 tests)
[^ toc](#table-of-contents)

| Test | What it verifies | Status | Build |
|------|-----------------|--------|-------|
| `GoalsControllerTests.Create_goal_returns_201` | POST /api/v1/goals -> 201 Created | Not tested | |
| `GoalsControllerTests.Get_nonexistent_goal_returns_404` | GET /api/v1/goals/{bad-id} -> 404 | Not tested | |

#### Frontend Component Tests -- bUnit (38 tests)
[^ toc](#table-of-contents)

| Test | What it verifies | Status | Build |
|------|-----------------|--------|-------|
| ClickToEditFieldTests.ReadOnly_renders_plain_text | ReadOnly mode shows bold text without pencil icon | Not tested | |
| ClickToEditFieldTests.Not_ReadOnly_shows_editable_span | Edit-eligible fields show pencil and editable span | Not tested | |
| ClickToEditFieldTests.IsEditing_shows_edit_template | Active editing shows edit template + cancel | Not tested | |
| ClickToEditFieldTests.Cancel_reverts_value | Cancel restores original value | Not tested | |
| ClickToEditFieldTests.IsDirty_true_when_value_changed | Dirty detection works for changed values | Not tested | |
| ClickToEditFieldTests.IsDirty_false_after_MarkSaved | MarkSaved resets dirty baseline | Not tested | |
| ClickToEditFieldTests.Dirty_indicator_shown | Modified fields show filled circle | Not tested | |
| ClickToEditFieldTests.ReadOnly_NavigateUrl_renders_link | Read-only links render as clickable anchors | Not tested | |
| ClickToEditFieldTests.Placeholder_shown_in_muted_style | Empty values show placeholder text | Not tested | |
| ClickToEditFieldTests.ShowSageTooltip_renders_icon | Sage fields show amber tooltip | Not tested | |
| ClickToEditFieldTests.HideCancel_hides_button | Cancel button hidden when HideCancel=true | Not tested | |
| EntitySelectorTests (6 tests) | ReadOnly/edit mode rendering, Sage label, MudAutocomplete | Not tested | |
| InlineChildEditorTests (7 tests) | Column headers, readonly, add/delete, empty state | Not tested | |
| RelatedCollectionTests (5 tests) | Collapse/expand, count badge, empty message | Not tested | |
| LinkableCollectionTests (5 tests) | Collapse/expand, search bar, override warning | Not tested | |
| NavMenuTests (4 tests) | Role-based nav visibility (Employee, Manager, HRAdmin, Executive) | Not tested | |

#### End-to-End Tests -- Playwright (140 tests)
[^ toc](#table-of-contents)

| Test | What it verifies | Status | Build |
|------|-----------------|--------|-------|
| LoginTests (2) | L1-L2: JWT login and token storage | Not tested | |
| NavigationTests (2) | N1-N2: Sidebar links and role filtering | Not tested | |
| DashboardTests (2) | D1-D2: KPI cards with values | Not tested | |
| GoalCrudTests (7) | G1-G7: Goal CRUD and scoping | Not tested | |
| GoalListGridTests (10) | GL1-GL10: Grid search, filter, sort, pagination, export | Not tested | |
| EmployeeDirectoryTests (16) | E1-E4, ED1-ED12: Employee grid features | Not tested | |
| DepartmentTests (3) | DEP1-DEP3: Department tree and detail | Not tested | |
| AuthTests (8) | AA1-AA8: Role chips, switching, Sage field access | Not tested | |
| ClickToEditTests (12) | CE1-CE12: Full browser click-to-edit behavior | Not tested | |
| FormComponentTests (23) | FC1-FC9, FR1-FR7, FS1-FS9: Form patterns | Not tested | |
| DataSyncTests (4) | S1-S4: Import/export workflows | Not tested | |
| ImportEngineTests (28) | IE1-IE12, FK1-FK8, RM1-RM8: Import scenarios | Not tested | |
| OrganogramTests (17) | O1, O5, O7-O10, O14, O16, O22-O27, OA1-OA3, OA5 | Not tested | |
| PanelTests (6) | PF1-PF6: Panel resize, pin, persistence | Not tested | |

### Test Gaps (not yet covered)
[^ toc](#table-of-contents)

| Area | What's missing | Priority |
|------|---------------|----------|
| API integration | Employee, Department, Sync, Auth controller tests | High |
| Validation | FluentValidation rules (CreateGoalValidator) not tested | Medium |
| Frontend (bUnit) | Covered (38 tests) | -- |
| E2E (Playwright) | Full user flow testing | Covered (140 tests) |
| Auth | JWT token generation/validation not tested | High |
| Audit | AuditLogger behaviour not tested | Medium |

> **Resolved gaps:** WhatsApp tests (ConversationEngine, flows, PinAuthService) are now covered by Tasks 16 and 19. Hangfire job tests (notification dispatch, goal reminders, session expiry) are covered by Task 18.

---

## Acceptance Criteria -- Web App
[^ toc](#table-of-contents)

### Dashboard (`/`)
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| D1 | See KPI cards: Active Goals, Pending Reviews, Feedback Given, Action Items | PW | Not tested | | |
| D2 | Cards show placeholder values (data wiring comes in later phases) | PW | Not tested | | |

### Goals (`/goals`, `/goals/new`, `/goals/{id}`, `/goals/{id}/edit`)
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| G1 | View a table of all goals with status, type, progress %, and due date | PW | Not tested | | |
| G2 | Create a new goal with title, description, type, weight, due date, and key results | PW | Not tested | | |
| G3 | Edit an existing goal's fields | PW | Not tested | | |
| G4 | Update goal progress via manual slider or key result current values | PW | Not tested | | |
| G5 | Delete a goal with confirmation dialog | PW | Not tested | | |
| G6 | New goals default to Draft status | PW | Not tested | | |
| G7 | Logged-in user only sees goals scoped to them (own goals, or direct reports if manager) | PW | Not tested | | |

### Authentication & Authorization (`/login`, app bar)
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| AA1 | Login with email returns JWT with role claims | PW | Not tested | | |
| AA2 | Role chips displayed in app bar showing current roles | PW | Not tested | | |
| AA3 | Clicking a role chip switches active role -- UI re-renders with that role's permissions | PW | Not tested | | |
| AA4 | Active role persists across page reloads (sessionStorage) | PW | Not tested | | |
| AA5 | Clicking active chip again deactivates -- returns to all-roles mode | PW | Not tested | | |
| AA6 | HR Admin role enables Sage field editing with override warning | PW | Not tested | | |
| AA7 | Employee can edit own PhoneNumber and PreferredChannel (Self role) | PW | Not tested | | |
| AA8 | Non-HR-Admin sees Sage fields as read-only with "Synced from Sage" label | PW | Not tested | | |
| AA9 | Employee sees only own goals on `/goals` list | PW | Not tested | | |
| AA10 | Manager sees own + direct reports' goals on `/goals` list | PW | Not tested | | |
| AA11 | DeptHead sees all department goals on `/goals` list | PW | Not tested | | |
| AA12 | HRAdmin/Executive sees all goals on `/goals` list | PW | Not tested | | |
| AA13 | Employee sees only own profile on `/employees` list | PW | Not tested | | |
| AA14 | Manager sees own + direct reports on `/employees` list | PW | Not tested | | |
| AA15 | DeptHead sees department employees on `/employees` list | PW | Not tested | | |
| AA16 | HRAdmin/Executive sees all employees on `/employees` list | PW | Not tested | | |

### CRUD Form Components
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| FC1 | EntitySelector shows clickable link in view mode | Both | Not tested | | |
| FC2 | EntitySelector shows MudAutocomplete with rich preview in edit mode | Both | Not tested | | |
| FC3 | EntitySelector Sage override shows amber warning for HR Admin | Both | Not tested | | |
| FC4 | RelatedCollection shows expandable section with count badge, collapsed by default | Both | Not tested | | |
| FC5 | InlineChildEditor shows editable table with add/delete in edit mode | Both | Not tested | | |
| FC6 | InlineChildEditor per-column IsReadOnly respected (Goal KeyResults status-dependent) | Both | Not tested | | |
| FC7 | LinkableCollection shows search bar to link existing entities in edit mode | Both | Not tested | | |
| FC8 | LinkableCollection shows X button to unlink entities | Both | Not tested | | |
| FC9 | LinkableCollection respects role access (HR Admin for Sage-owned FKs) | Both | Not tested | | |

### GoalList Standard Grid (`/goals`)
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| GL1 | Search across title, employee, status, type | PW | Not tested | | |
| GL2 | Excel-style column filters on Status, Type, Employee | PW | Not tested | | |
| GL3 | Sortable columns | PW | Not tested | | |
| GL4 | Pagination (25 default, 10/25/50/100) | PW | Not tested | | |
| GL5 | Dense/comfortable toggle | PW | Not tested | | |
| GL6 | CSV export | PW | Not tested | | |
| GL7 | Quick actions (view, edit, delete) | PW | Not tested | | |
| GL8 | Progress bars with color coding | PW | Not tested | | |
| GL9 | Status defaults to Active filter | PW | Not tested | | |
| GL10 | Row click navigates to goal detail | PW | Not tested | | |

### Form Refactors
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| FR1 | Employee form uses .pms-form styling with compact two-column grid | PW | Not tested | | |
| FR2 | Employee Manager/Department show EntitySelector (HR Admin editable, others read-only) | PW | Not tested | | |
| FR3 | Employee DirectReports uses LinkableCollection (HR Admin can link/unlink) | PW | Not tested | | |
| FR4 | Employee Goals uses LinkableCollection | PW | Not tested | | |
| FR5 | Department Head uses EntitySelector with search (replaced MudSelect) | PW | Not tested | | |
| FR6 | Department Employees uses LinkableCollection (HR Admin) | PW | Not tested | | |
| FR7 | Goal ParentGoal visible and editable in Draft (was hidden) | PW | Not tested | | |
| FR8 | Goal KeyResults use InlineChildEditor | | Not tested | | |
| FR9 | Goal ChildGoals visible as RelatedCollection (was hidden) | | Not tested | | |
| FR10 | All Sage fields show "Synced from Sage" label consistently in view and edit modes | | Not tested | | |
| FR11 | Embedded mode works for Employee and Department (organogram panel) | | Not tested | | |

### Employee Directory (`/employees`, `/employees/{id}`)
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| E1 | View a searchable table of all active employees | PW | Not tested | | |
| E2 | See employee detail with Sage-synced fields (read-only) and PMS-owned fields (editable) | PW | Not tested | | |
| E3 | Edit PMS-owned fields: Role (multi-select), Phone, Preferred Channel | PW | Not tested | | |
| E4 | See employee's direct reports and goal summary | PW | Not tested | | |

### Departments (`/departments`, `/departments/{id}`)
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| DEP1 | View department tree on left, selected department detail on right | PW | Not tested | | |
| DEP2 | See department employees and head assignment | PW | Not tested | | |
| DEP3 | Edit department head assignment | PW | Not tested | | |

### Data Sync (`/admin/sync`)
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| S1 | **PMS Bulk Edit:** Export current employees as Excel, re-upload with changes, preview diff, apply | PW | Not tested | | |
| S2 | **Sage Import:** Upload Sage Excel export, preview creates/updates/deactivations, apply | PW | Not tested | | |
| S3 | View sync history with timestamps and change counts | PW | Not tested | | |
| S4 | Auto-detect file type (Sage vs PMS Bulk Edit) on upload | PW | Not tested | | |

### Login (`/login`)
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| L1 | Enter email, receive JWT token, stored in localStorage | PW | Not tested | | |
| L2 | Auth token attached to all subsequent API requests | PW | Not tested | | |

### Navigation
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| N1 | Sidebar shows grouped links: Dashboard, Goals, Directory, Data Sync | Both | Not tested | | |
| N2 | Role-based filtering: non-admin users don't see Admin section | Both | Not tested | | |

### Organogram (`/organogram`)
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| O1 | Organogram page loads and renders unified department/employee tree (d3-flextree) | PW | Not tested | | |
| O2 | Department cards show black background (#000000), gray border, AccountTree icon, name, head, headcount, sub-dept count | | Not tested | | |
| O3 | Employee cards show dark background (#1c2333), blue header (#3b82f6), name, title, direct reports count | | Not tested | | |
| O4 | Department heads have a Crown icon; regular employees have a People icon | | Not tested | | |
| O5 | Search bar finds employees and departments, zooms to selected result | PW | Not tested | | |
| O6 | Search results formatted: employees as "Name -- Title (Department)", departments as "Name (N employees)" | | Not tested | | |
| O7 | Breadcrumb trail accumulates on drill-down, clicking breadcrumb navigates back to that level | PW | Not tested | | |
| O8 | Click on node selects it (highlight border) and opens collapsible right detail panel | PW | Not tested | | |
| O9 | Detail panel embeds EmployeeDetail or DepartmentDetail form with in-place editing (Embedded=true) | PW | Not tested | | |
| O10 | Detail panel auto-opens on select, collapses on deselect or close button | PW | Not tested | | |
| O11 | Focus drill-down (magnifier icon) filters tree to node's subtree with accumulating breadcrumbs | | Not tested | | |
| O12 | Expand hierarchy (tree icon) recursively expands all children from the clicked node | | Not tested | | |
| O13 | Floating action icons (magnifier + expand) appear outside each node card | | Not tested | | |
| O14 | Organogram link appears in sidebar under Organisation group (with Directory; no Departments entry) | PW | Not tested | | |
| O15 | My Team widget on Dashboard links to /organogram | | Not tested | | |
| O16 | Loading state shows spinner while data loads | PW | Not tested | | |
| O17 | Error state shows alert with retry button when API fails | | Not tested | | |
| O18 | Chart is pannable and zoomable (mouse drag + scroll wheel) | | Not tested | | |
| O19 | Chart has white background with dark/thick connection lines (#4b5563, 2px) | | Not tested | | |
| O20 | Compact mode enabled for narrower subtrees | | Not tested | | |
| O21 | ResizeObserver handles chart resizing when detail panel opens/closes | | Not tested | | |
| O22 | Navigate to /organogram?highlight={id} auto-selects, expands ancestors, and centers on the employee | PW | Not tested | | |
| O23 | Three hover action icons appear above card on mouse hover (magnifier, tree, chevron) | PW | Not tested | | |
| O24 | Magnifier icon drills down to subtree with breadcrumb accumulation | PW | Not tested | | |
| O25 | Tree icon recursively expands full hierarchy + auto-fits | PW | Not tested | | |
| O26 | Chevron icon toggles next level (expand/collapse one level) | PW | Not tested | | |
| O27 | Double-click on card toggles next level | PW | Not tested | | |
| O28 | Selection shows amber background glow behind card (not overlay on top) | | Not tested | | |
| O29 | Works in Safari -- no foreignObject positioning bugs on click, select, expand | | Not tested | | |
| O30 | Works in Chrome -- all features functional | | Not tested | | |

> **Manual-only organogram tests:** O18 (pan/zoom feel), O19 (connection line styling), O20 (compact mode quality), O21 (ResizeObserver timing), O28 (amber glow visual), OA4 (SVG drag-and-drop) -- these are kept as manual tests because they involve subjective visual assessment or browser-specific behaviors that are fragile/unreliable in automated testing.

#### HR Admin Only
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| OA1 | HR Admin can reassign manager and move department via detail panel or drag-and-drop | PW | Not tested | | |
| OA2 | "Reassign Manager" opens dialog with employee picker and Sage override warning | PW | Not tested | | |
| OA3 | "Move to Department" opens dialog with department picker and Sage override warning | PW | Not tested | | |
| OA4 | Drag-and-drop enabled for HR Admin (disabled for other roles) | | Not tested | | |
| OA5 | Successful reassignment refreshes the chart | PW | Not tested | | |

### Employee Directory Enhancements (`/employees`)
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| ED1 | Excel-style column filters on Department, Role, Channel, Status | PW | Not tested | | |
| ED2 | Sortable columns (click header to sort ascending/descending) | PW | Not tested | | |
| ED3 | Pagination with 25 default, options 10/25/50/100 | PW | Not tested | | |
| ED4 | Avatar initials column with consistent colours | PW | Not tested | | |
| ED5 | Manager column showing reporting line | PW | Not tested | | |
| ED6 | Channel indicator (Web/WhatsApp icons) | PW | Not tested | | |
| ED7 | Quick actions: View Profile, View Goals, View in Organogram | PW | Not tested | | |
| ED8 | CSV export of filtered results | PW | Not tested | | |
| ED9 | Dense/comfortable toggle | PW | Not tested | | |
| ED10 | Search across name, email, title, department, role | PW | Not tested | | |
| ED11 | Status defaults to Active filter | PW | Not tested | | |
| ED12 | "View in Organogram" navigates to /organogram?highlight={id} and highlights the employee | PW | Not tested | | |

### CRUD Entity Form Standard
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| FS1 | All entity forms use .pms-form CSS class with compact two-column grid layout | PW | Not tested | | |
| FS2 | Field labels use 11px uppercase gray style consistently | PW | Not tested | | |
| FS3 | Section dividers and headers follow standard styling | PW | Not tested | | |
| FS4 | EntitySelector shows clickable link in view mode, MudAutocomplete with rich preview in edit mode | PW | Not tested | | |
| FS5 | EntitySelector search fires after 2+ characters with debounce | PW | Not tested | | |
| FS6 | Sage-owned fields show "Synced from Sage" label for non-HR-Admin, editable with warning for HR Admin | PW | Not tested | | |
| FS7 | RelatedCollection shows count badge, collapsed by default, expands to clickable list | PW | Not tested | | |
| FS8 | InlineChildEditor shows editable table with add/delete in edit mode, read-only in view mode | PW | Not tested | | |
| FS9 | Goal.ParentGoal visible and editable in Draft status (was hidden) | PW | Not tested | | |
| FS10 | Goal.ChildGoals visible as RelatedCollection (was hidden) | | Not tested | | |
| FS11 | Department Head uses EntitySelector with search (replaces MudSelect dropdown) | | Not tested | | |
| FS12 | KeyResults use InlineChildEditor with per-column IsReadOnly for status-dependent editability | | Not tested | | |

### Click-to-Edit
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| CE1 | In view mode, no dashed underlines or edit affordances visible | Both | Not tested | | |
| CE2 | In edit mode, editable fields show dashed underline | Both | Not tested | | |
| CE3 | Hovering editable field shows pencil icon + blue background | Both | Not tested | | |
| CE4 | Clicking editable field transforms to inline input | Both | Not tested | | |
| CE5 | X button or Escape cancels inline edit | Both | Not tested | | |
| CE6 | Tab key moves to next editable field | PW | Not tested | | |
| CE7 | Modified fields show dirty indicator (filled circle) | Both | Not tested | | |
| CE8 | Save button persists all dirty fields in one API call | PW | Not tested | | |
| CE9 | Sage-owned fields show amber info tooltip instead of text labels | Both | Not tested | | |
| CE10 | ReadOnly fields display plain text (no dashed underline, no pencil) | Both | Not tested | | |
| CE11 | NavigateUrl fields show as clickable blue link in read-only mode | Both | Not tested | | |
| CE12 | Placeholder text shown in muted style when value is empty | Both | Not tested | | |

### Panel Features
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| PF1 | Draggable splitter resizes detail panel (400-800px) | PW | Not tested | | |
| PF2 | Pin toggle keeps panel open on chart clicks when pinned | PW | Not tested | | |
| PF3 | Unpinned panel auto-retracts on chart background click | PW | Not tested | | |
| PF4 | Panel width persisted in localStorage when pinned | PW | Not tested | | |
| PF5 | Panel header shows edit/save/cancel buttons for embedded forms | PW | Not tested | | |
| PF6 | Closing panel silently refreshes chart data without full reload | PW | Not tested | | |

### Organisation Section
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| OS1 | Sentence flow: "Title (job title) in Department (department) reports to Manager (manager)" | | Not tested | | |
| OS2 | Sage fields show amber info tooltip instead of text labels | | Not tested | | |
| OS3 | Department head warning dialog when moving head to different department | | Not tested | | |

### ERD Updates
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| ERD1 | Sage-synced fields marked with <<sage>> stereotype in amber on ERD | | Not tested | | |
| ERD2 | Minimap viewport navigator in bottom-right corner | | Not tested | | |
| ERD3 | Minimap supports drag viewport, click-to-navigate, scroll-to-zoom | | Not tested | | |

---

## Acceptance Criteria -- Import Engine
[^ toc](#table-of-contents)

### Unified Import Engine (round-trip)
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| IE1 | Export spreadsheet contains both Employees and Departments sheets with current data | PW | Not tested | | |
| IE2 | Edit a department name in the exported spreadsheet, re-import, verify change applied | PW | Not tested | | |
| IE3 | Edit an employee field (e.g., Title, PhoneNumber) in spreadsheet, re-import, verify update | PW | Not tested | | |
| IE4 | Add a new employee row (no Id, no SageId) with FirstName/LastName/Email, re-import, verify created | PW | Not tested | | |
| IE5 | Add a new department row (no Id, no SageId) with Name, re-import, verify created | PW | Not tested | | |
| IE6 | Change an employee's DepartmentName column to a different department, re-import, verify department changed | PW | Not tested | | |
| IE7 | Change an employee's ManagerEmail column to a different manager, re-import, verify manager changed and ManagerChanges list includes it | PW | Not tested | | |
| IE8 | Leave a field blank for an existing employee, re-import, verify field is NOT cleared (blank = no change) | PW | Not tested | | |
| IE9 | Result summary counts (created/updated/deactivated/skipped) match actual changes | PW | Not tested | | |
| IE10 | Per-row errors reported with row label (e.g., "Employees row 5: ...") | PW | Not tested | | |
| IE11 | Partial failure: valid rows still apply when other rows have errors | PW | Not tested | | |
| IE12 | Mixed matching: rows with SageId match by SageId, rows with Id match by Id, rows with both use Id | PW | Not tested | | |

### Excel Export UX
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| EX1 | Employees sheet formatted as an Excel table with alternating row colours (TableStyleMedium9) | | Not tested | | |
| EX2 | Departments sheet formatted as an Excel table with alternating row colours | | Not tested | | |
| EX3 | Headers are frozen (first row stays visible when scrolling) on both sheets | | Not tested | | |
| EX4 | DepartmentName column (Employees) has dropdown data validation sourced from Lookups | | Not tested | | |
| EX5 | ManagerEmail column (Employees) has dropdown data validation sourced from Lookups | | Not tested | | |
| EX6 | HeadEmail column (Departments) has dropdown data validation sourced from Lookups | | Not tested | | |
| EX7 | ParentDepartmentName column (Departments) has dropdown data validation sourced from Lookups | | Not tested | | |
| EX8 | Role column has inline dropdown validation with Employee, Manager, DepartmentHead, HRAdmin, Executive | | Not tested | | |
| EX9 | PreferredChannel column has inline dropdown validation with Web, WhatsApp | | Not tested | | |
| EX10 | Status column has inline dropdown validation with Active, Inactive | | Not tested | | |
| EX11 | Inactive employee rows highlighted in light red via conditional formatting | | Not tested | | |
| EX12 | All header cells have comments explaining the column purpose | | Not tested | | |
| EX13 | Columns auto-sized to content width | | Not tested | | |
| EX14 | Hidden Lookups sheet contains sorted EmployeeEmails and DepartmentNames | | Not tested | | |
| EX15 | All dropdown validations use Warning error style (not Stop -- allows custom entry) | | Not tested | | |
| EX16 | Employees sheet is the active tab when file opens | | Not tested | | |

### FK Resolution
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| FK1 | DepartmentName resolves to department by case-insensitive name match | PW | Not tested | | |
| FK2 | ManagerEmail resolves to employee by case-insensitive email match | PW | Not tested | | |
| FK3 | HeadEmail resolves to employee by case-insensitive email match | PW | Not tested | | |
| FK4 | ParentDepartmentName resolves to department by case-insensitive name match | PW | Not tested | | |
| FK5 | Ambiguous department name (multiple matches) produces error, row not skipped | PW | Not tested | | |
| FK6 | Unknown email address produces error with the email in the message | PW | Not tested | | |
| FK7 | Unknown department name produces error with the name in the message | PW | Not tested | | |
| FK8 | Blank FK value leaves relationship unchanged (does not clear it) | PW | Not tested | | |

### Record Matching
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| RM1 | Employee matched by Id when Id column is populated | PW | Not tested | | |
| RM2 | Employee matched by SageEmployeeId when Id is blank but SageEmployeeId is present | PW | Not tested | | |
| RM3 | Employee created as new when neither Id nor SageEmployeeId matches existing records | PW | Not tested | | |
| RM4 | Department matched by Id when Id column is populated | PW | Not tested | | |
| RM5 | Department matched by SageDepartmentId when Id is blank but SageDepartmentId is present | PW | Not tested | | |
| RM6 | Department created as new when neither Id nor SageDepartmentId matches existing records | PW | Not tested | | |
| RM7 | New employee row missing FirstName, LastName, or Email is rejected with error | PW | Not tested | | |
| RM8 | New department row missing Name is rejected with error | PW | Not tested | | |

### Deactivation & Reactivation
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| DA1 | Setting Status=Inactive on an active employee soft-deletes them (IsDeleted=true, DeletedAt set) | | Not tested | | |
| DA2 | Setting Status=Active on a soft-deleted employee reactivates them (IsDeleted=false, DeletedAt cleared) | | Not tested | | |
| DA3 | Blank Status column leaves employee's active/deleted state unchanged | | Not tested | | |
| DA4 | Deactivated employees counted separately in result summary (EmployeesDeactivated) | | Not tested | | |
| DA5 | Preview shows "Deactivate" action for rows that will be soft-deleted | | Not tested | | |
| DA6 | Preview shows "Active -> Inactive" or "Inactive -> Active" in change details for status changes | | Not tested | | |

### Import Preview
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| IP1 | Employee changes grouped by action (New, Update, Deactivate, Unchanged) in expansion panel | | Not tested | | |
| IP2 | Department changes grouped by action (New, Update, Unchanged) in expansion panel | | Not tested | | |
| IP3 | Field-level diff detail shown for each changed record (e.g., 'Title: "Old" -> "New"') | | Not tested | | |
| IP4 | Manager changes shown in dedicated expansion panel with previous/new manager names | | Not tested | | |
| IP5 | Errors displayed in red alert banner at top of preview | | Not tested | | |
| IP6 | "Show/Hide N unchanged" toggle for unchanged employees and departments | | Not tested | | |
| IP7 | Summary chips show counts: +N new, ~N updated, -N deactivated, N unchanged | | Not tested | | |
| IP8 | "Confirm & Apply Changes" button opens confirmation dialog with change summary | | Not tested | | |
| IP9 | Errors in preview disable the "Confirm & Apply" button | | Not tested | | |
| IP10 | "Cancel" button clears preview state and selected file | | Not tested | | |

---

## Acceptance Criteria -- API
[^ toc](#table-of-contents)

| # | Endpoint | Criteria | Auto | Status | Build | Notes |
|---|----------|---------|------|--------|-------|-------|
| A1 | `POST /api/v1/auth/login` | Valid email -> 200 + JWT; invalid -> 401 | | Not tested | | |
| A2 | `GET /api/v1/goals` | Returns all non-deleted goals with employee name and KR count | | Not tested | | |
| A3 | `POST /api/v1/goals` | Creates goal + KRs -> 201; missing employee -> 400 | | Not tested | | |
| A4 | `GET /api/v1/goals/{id}` | Returns goal detail with KRs; not found -> 404 | | Not tested | | |
| A5 | `PUT /api/v1/goals/{id}` | Updates fields -> 204; not found -> 404 | | Not tested | | |
| A6 | `PUT /api/v1/goals/{id}/progress` | Updates manual % or KR values -> 204 | | Not tested | | |
| A7 | `DELETE /api/v1/goals/{id}` | Soft deletes -> 204 | | Not tested | | |
| A8 | `GET /api/v1/employees` | Returns all active employees with department info | | Not tested | | |
| A9 | `GET /api/v1/employees/{id}` | Returns employee detail with direct reports + goal count | | Not tested | | |
| A10 | `PUT /api/v1/employees/{id}` | Updates PMS-owned fields only -> 204 | | Not tested | | |
| A11 | `GET /api/v1/departments` | Returns flat department list with head/employee counts | | Not tested | | |
| A12 | `GET /api/v1/departments/{id}` | Returns department with employees + hierarchy | | Not tested | | |
| A13 | `PUT /api/v1/departments/{id}` | Updates head assignment -> 204 | | Not tested | | |
| A14 | `GET /api/v1/sync/summary` | Returns employee/dept counts + last sync timestamp | | Not tested | | |
| A15 | `GET /api/v1/sync/export` | Downloads Excel with both Employees and Departments sheets, formatted tables, dropdowns, and validation | | Not tested | | |
| A16 | `POST /api/v1/sync/preview` | Returns change preview with per-row diffs, manager changes, errors, and summary counts without applying | | Not tested | | |
| A17 | `POST /api/v1/sync/upload` | Applies import, records sync history -> 200 + result counts; errors -> 400 with result | | Not tested | | |
| A18 | `GET /api/v1/sync/history` | Paginated sync history with triggered-by name, per-entity counts, and status | | Not tested | | |
| A19 | `GET /api/v1/organogram` | Returns flat list of employee + department nodes with parent links, headcount, head flags | | Not tested | | |
| A20 | Any endpoint (no JWT) | Unauthenticated request returns 401 Unauthorized | | Not tested | | |
| A21 | `POST /api/v1/auth/login` | Login endpoint accessible without JWT (`[AllowAnonymous]`) | | Not tested | | |
| A22 | `GET /api/v1/goals` (Employee) | Returns only the logged-in employee's goals | | Not tested | | |
| A23 | `GET /api/v1/goals` (Manager) | Returns own + direct reports' goals | | Not tested | | |
| A24 | `GET /api/v1/goals` (HRAdmin) | Returns all goals | | Not tested | | |
| A25 | `GET /api/v1/employees` (Employee) | Returns only own profile | | Not tested | | |
| A26 | `GET /api/v1/employees` (Manager) | Returns own + direct reports | | Not tested | | |
| A27 | `GET /api/v1/employees` (HRAdmin) | Returns all employees | | Not tested | | |
| A28 | `GET /api/v1/sync/export` (non-HRAdmin) | Returns 403 Forbidden | | Not tested | | |
| A29 | `POST /api/v1/sync/preview` (non-HRAdmin) | Returns 403 Forbidden | | Not tested | | |
| A30 | `POST /api/v1/sync/upload` (non-HRAdmin) | Returns 403 Forbidden | | Not tested | | |
| A31 | `GET /api/v1/sync/history` (non-HRAdmin) | Returns 403 Forbidden | | Not tested | | |
| A32 | `PUT /api/v1/employees/{id}/reset-pin` (non-HRAdmin) | Returns 403 Forbidden | | Not tested | | |
| A33 | `PUT /api/v1/employees/{id}/unlock` (non-HRAdmin) | Returns 403 Forbidden | | Not tested | | |
| A34 | `PUT /api/v1/departments/{id}` (non-HRAdmin) | Returns 403 Forbidden for head update | | Not tested | | |

---

## Acceptance Criteria -- WhatsApp
[^ toc](#table-of-contents)

| # | Flow | Criteria | Auto | Status | Build | Notes |
|---|------|---------|------|--------|-------|-------|
| W3 | PIN Auth | Phone number + 4-digit PIN authenticates employee | | Not tested | | |
| W4 | Webhook verification | WhatsApp Cloud API challenge/response handshake works | | Not tested | | |

### WhatsApp Conversation Flows
[^ toc](#table-of-contents)

| # | Flow | Criteria | Auto | Status | Build | Notes |
|---|------|---------|------|--------|-------|-------|
| WA-PIN | PIN Setup | First-time user sees welcoming prompt, 4-digit validation rejects non-numeric and wrong-length | | Not tested | | |
| WA-MENU | Main Menu | Main menu shows 3 reply buttons (Goals/Reviews/Feedback), accepts both tap and typed text ("1", "goals") | | Not tested | | |
| WA-GOALS | Goal Progress | Goal list displayed as List Message with progress %, Main Menu as last row, works even with 1-2 goals | | Not tested | | |
| WA-DETAIL | Goal Detail | Goal detail shows title, status, progress, due date; KRs listed with boolean as Complete/Incomplete; action list (Update/Back/Menu) | | Not tested | | |
| WA-UPDATE-SIMPLE | Simple Update | Goals without KRs prompt for 0-100 number, validates range, updates progress, returns to detail | | Not tested | | |
| WA-UPDATE-KR | KR Update | KR list shown for selection; numeric KRs prompt for number; boolean KRs show Yes/No reply buttons | | Not tested | | |
| WA-NAV | Navigation | "home" returns to main menu from any flow; "back" returns to previous flow; Main Menu row in every list | | Not tested | | |
| WA-STATUS | Status Notifications | Delivery/read receipt webhooks (no messages property) return 200 without errors or processing | | Not tested | | |

### WhatsApp Session Management
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| WS1 | WhatsApp messages create/resume a ConversationSession | | Not tested | | |
| WS2 | Sessions expire after 30 minutes of inactivity | | Not tested | | |
| WS3 | All WhatsApp messages logged to MessageLog | | Not tested | | |
| WS4 | First-time WhatsApp user prompted to set up PIN | | Not tested | | |
| WS5 | PIN required for sensitive actions (viewing goals, updating progress) | | Not tested | | |
| WS6 | Rate limiting on PIN attempts (lock after 3 failures for 15 minutes) | | Not tested | | |

### Notifications
[^ toc](#table-of-contents)

| # | Criteria | Auto | Status | Build | Notes |
|---|---------|------|--------|-------|-------|
| NT1 | Goal deadline reminder notification created 7 days before due date | | Not tested | | |
| NT2 | Notifications dispatched via WhatsApp for WhatsApp-preferred employees | | Not tested | | |
| NT3 | Failed notifications retried up to 3 times | | Not tested | | |
| NT4 | Notification status tracked (Pending -> Sent -> Delivered or Failed) | | Not tested | | |

---

## Bugs & Issues
[^ toc](#table-of-contents)

_No bugs reported yet. When testing, describe what you tried and what happened -- Claude will log issues here._

| # | Area | Description | Severity | Status | Fix commit |
|---|------|------------|----------|--------|------------|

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
- Unified Import Engine with FK resolution by name/email
- Excel export with tables, dropdowns, validation, conditional formatting
- Import preview with grouped changes, field-level diffs, manager change tracking
