# Test Acceptance Criteria

> **Living document** -- this is the single acceptance criteria specification for the entire PMS product. It grows with each phase as new features are delivered. Sections are grouped by feature area (Goals, Reviews, Feedback, etc.), not by phase. Phase 1 criteria form the foundation; Phase 2+ criteria will be added as new sections or rows within existing sections.
>
> This document is a **test specification** -- it defines what to test and whether each criterion has automated coverage. It does not track pass/fail results or bug status. Test results are recorded in auto-generated test reports; bugs are tracked in git issues.
>
> **Companion to:** [Phase 1 Implementation Plan](P1-2026-03-19-pms-phase1-foundation-goals.md)

---

## Table of Contents

- [Test Matrix](#test-matrix)
  - [Automated Tests (228 tests across 6 projects)](#automated-tests-228-tests-across-6-projects)
    - [Domain Tests (21 tests)](#domain-tests-21-tests)
    - [Application Tests (13 tests)](#application-tests-13-tests)
    - [Infrastructure Tests (14 tests)](#infrastructure-tests-14-tests)
    - [API Integration Tests (14 tests)](#api-integration-tests-14-tests)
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
- [Task Status](#task-status)

---

## Test Matrix
[^ toc](#table-of-contents)

### Automated Tests (228 tests across 6 projects)
[^ toc](#table-of-contents)

Run all tests: `dotnet test` from the solution root.

#### Domain Tests (21 tests)
[^ toc](#table-of-contents)

| # | Test | What it verifies | Automation |
|---|------|-----------------|------------|
| 1 | `EmployeeTests.New_employee_has_default_role_Employee` | New employees default to Employee role | Automated |
| 2 | `EmployeeTests.Employee_can_have_multiple_roles_via_flags` | Flags enum supports Manager + Employee combo | Automated |
| 3 | `EmployeeTests.Employee_default_preferred_channel_is_Web` | Default channel is Web, not WhatsApp | Automated |
| 4 | `EmployeeTests.Employee_soft_delete_sets_IsDeleted_and_DeletedAt` | Soft delete sets both flags | Automated |
| 5 | `EmployeeTests.Employee_FullName_returns_first_and_last` | FullName computed property works | Automated |
| 6 | `GoalTests.New_goal_defaults_to_Draft_status` | Goals start as Draft | Automated |
| 7 | `GoalTests.Goal_progress_calculated_from_key_results` | Progress = average of key result percentages | Automated |
| 8 | `GoalTests.Goal_with_no_key_results_uses_manual_progress` | Falls back to manual % when no KRs | Automated |
| 9 | `GoalTests.Goal_defaults_to_Individual_type` | Default goal type is Individual | Automated |
| 10 | `KeyResultTests.Progress_percentage_calculated_correctly` | 50/200 = 25% | Automated |
| 11 | `KeyResultTests.Progress_capped_at_100_percent` | 15/10 returns 100%, not 150% | Automated |
| 12 | `KeyResultTests.Zero_target_returns_zero_progress` | Division by zero handled gracefully | Automated |
| 13 | `ConversationSessionTests.New_session_defaults_to_Active` | New sessions start with Active status | Automated |
| 14 | `ConversationSessionTests.IsExpired_returns_true_after_timeout` | Session expiry detected after inactivity window | Automated |
| 15 | `ConversationSessionTests.IsExpired_returns_false_within_timeout` | Active session not falsely expired | Automated |
| 16 | `ConversationSessionTests.Expire_sets_status_and_clears_flow` | Expire method sets Expired status and clears current flow | Automated |
| 17 | `NotificationTests.New_notification_defaults_to_Pending` | New notifications start as Pending | Automated |
| 18 | `NotificationTests.CanRetry_true_when_failed_under_max` | Failed notification with retries remaining is retryable | Automated |
| 19 | `NotificationTests.CanRetry_false_when_max_retries_exceeded` | Notification at max retries is not retryable | Automated |
| 20 | `NotificationTests.MarkFailed_increments_retry_count` | Each failure increments the retry counter | Automated |
| 21 | `NotificationTests.MarkSent_sets_status_and_timestamp` | MarkSent updates status to Sent with timestamp | Automated |

#### Application Tests (13 tests)
[^ toc](#table-of-contents)

| # | Test | What it verifies | Automation |
|---|------|-----------------|------------|
| 1 | `CreateGoalCommandTests.Creates_goal_with_key_results` | Goal + child KRs created in one command | Automated |
| 2 | `CreateGoalCommandTests.Throws_when_employee_not_found` | Can't create goal for nonexistent employee | Automated |
| 3 | `UpdateGoalProgressCommandTests.Updates_manual_progress` | Manual progress slider persists | Automated |
| 4 | `UpdateGoalProgressCommandTests.Updates_key_result_current_value` | KR progress update flows through | Automated |
| 5 | `SyncEngineTests.Creates_new_employee_when_SageId_not_found` | New Sage employee -> create in PMS | Automated |
| 6 | `SyncEngineTests.Updates_existing_employee_when_data_changed` | Changed Sage data -> update PMS employee | Automated |
| 7 | `SyncEngineTests.Deactivates_employee_missing_from_source` | Employee gone from Sage -> soft delete | Automated |
| 8 | `GetOrganogramQueryHandlerTests.Handle_ReturnsEmployeeAndDepartmentNodes` | Organogram returns both employee and department nodes with correct parent links | Automated |
| 9 | `GetOrganogramQueryHandlerTests.Handle_SetsIsDepartmentHead_WhenEmployeeIsHead` | Department head flag set correctly from Department.HeadId | Automated |
| 10 | `PinAuthServiceTests.HashPin_produces_different_hashes_for_same_pin` | Salt ensures unique hashes per call | Automated |
| 11 | `PinAuthServiceTests.VerifyPin_returns_true_for_correct_pin` | Correct PIN validates against stored hash | Automated |
| 12 | `PinAuthServiceTests.VerifyPin_returns_false_for_wrong_pin` | Wrong PIN rejected | Automated |
| 13 | `PinAuthServiceTests.VerifyPin_returns_false_for_malformed_hash` | Malformed hash handled gracefully | Automated |

#### Infrastructure Tests (14 tests)
[^ toc](#table-of-contents)

| # | Test | What it verifies | Automation |
|---|------|-----------------|------------|
| 1 | `RepositoryTests.AddAsync_persists_entity` | Entity saved and retrievable by ID | Automated |
| 2 | `RepositoryTests.FindAsync_filters_correctly` | Predicate filtering works (e.g., find managers) | Automated |
| 3 | `RepositoryTests.Soft_deleted_entities_are_filtered_by_default` | Global query filter excludes deleted entities | Automated |
| 4 | `ExcelSyncProviderTests.Reads_employees_from_Excel` | ClosedXML parses employee rows correctly | Automated |
| 5 | `ExcelSyncProviderTests.Reads_departments_from_Excel` | ClosedXML parses department rows correctly | Automated |
| 6 | `ExcelSyncProviderTests.Throws_on_missing_required_columns` | Bad Excel files rejected with clear error | Automated |
| 7 | `GoalDeadlineReminderJobTests.Creates_reminder_for_goals_due_in_7_days` | Reminder created for goals approaching deadline | Automated |
| 8 | `GoalDeadlineReminderJobTests.Does_not_create_duplicate_reminders` | Existing reminder prevents duplicate creation | Automated |
| 9 | `GoalDeadlineReminderJobTests.Does_not_create_reminder_for_goals_due_beyond_7_days` | Goals with distant deadlines are ignored | Automated |
| 10 | `NotificationDispatchJobTests.Dispatches_pending_notifications` | Pending notifications are dispatched to WhatsApp | Automated |
| 11 | `NotificationDispatchJobTests.Ignores_already_sent_notifications` | Already-sent notifications are not re-dispatched | Automated |
| 12 | `SessionExpiryJobTests.Expires_sessions_inactive_for_30_minutes` | Idle sessions auto-expired after 30 min | Automated |
| 13 | `SessionExpiryJobTests.Does_not_expire_recently_active_sessions` | Active sessions left alone | Automated |
| 14 | `SessionExpiryJobTests.Does_not_expire_already_completed_sessions` | Completed sessions not re-expired | Automated |

#### API Integration Tests (14 tests)
[^ toc](#table-of-contents)

| # | Test | What it verifies | Automation |
|---|------|-----------------|------------|
| 1 | `GoalsControllerTests.Create_goal_returns_201` | POST /api/v1/goals -> 201 Created | Automated |
| 2 | `GoalsControllerTests.Get_nonexistent_goal_returns_404` | GET /api/v1/goals/{bad-id} -> 404 | Automated |
| 3 | `GoalsControllerTests.Unauthenticated_request_returns_401` | No JWT -> 401 Unauthorized | Automated |
| 4 | `GoalsControllerTests.Employee_sees_only_own_goals` | Employee role-based goal filtering | Automated |
| 5 | `GoalsControllerTests.HRAdmin_sees_all_goals` | HRAdmin sees all goals | Automated |
| 6 | `GoalsControllerTests.Employee_list_filtered_by_role` | Employee sees only self in employee list | Automated |
| 7 | `GoalsControllerTests.Create_goal_with_boolean_kr_via_api` | Boolean KR target clamped to 1 | Automated |
| 8 | `GoalsControllerTests.Update_boolean_kr_clamps_value` | Boolean KR progress clamped to 1 | Automated |
| 9 | `DepartmentsControllerTests.Employee_sees_only_own_department` | DEP4: Employee department filtering | Automated |
| 10 | `DepartmentsControllerTests.Manager_sees_own_and_reports_departments` | DEP5: Manager department filtering | Automated |
| 11 | `DepartmentsControllerTests.DeptHead_sees_own_department_subtree` | DEP6: DeptHead subtree filtering | Automated |
| 12 | `DepartmentsControllerTests.HRAdmin_sees_all_departments` | DEP7: HRAdmin sees all departments | Automated |
| 13 | `DepartmentsControllerTests.Employee_search_returns_filtered_results` | PERF1: Search pushed to database | Automated |
| 14 | `OrganogramControllerTests.DeptHead_organogram_scoped_to_department_subtree` | O32: DeptHead organogram scoping | Automated |

#### Frontend Component Tests -- bUnit (38 tests)
[^ toc](#table-of-contents)

| # | Test | What it verifies | Automation |
|---|------|-----------------|------------|
| 1 | ClickToEditFieldTests.ReadOnly_renders_plain_text | ReadOnly mode shows bold text without pencil icon | Automated |
| 2 | ClickToEditFieldTests.Not_ReadOnly_shows_editable_span | Edit-eligible fields show pencil and editable span | Automated |
| 3 | ClickToEditFieldTests.IsEditing_shows_edit_template | Active editing shows edit template + cancel | Automated |
| 4 | ClickToEditFieldTests.Cancel_reverts_value | Cancel restores original value | Automated |
| 5 | ClickToEditFieldTests.IsDirty_true_when_value_changed | Dirty detection works for changed values | Automated |
| 6 | ClickToEditFieldTests.IsDirty_false_after_MarkSaved | MarkSaved resets dirty baseline | Automated |
| 7 | ClickToEditFieldTests.Dirty_indicator_shown | Modified fields show filled circle | Automated |
| 8 | ClickToEditFieldTests.ReadOnly_NavigateUrl_renders_link | Read-only links render as clickable anchors | Automated |
| 9 | ClickToEditFieldTests.Placeholder_shown_in_muted_style | Empty values show placeholder text | Automated |
| 10 | ClickToEditFieldTests.ShowSageTooltip_renders_icon | Sage fields show amber tooltip | Automated |
| 11 | ClickToEditFieldTests.HideCancel_hides_button | Cancel button hidden when HideCancel=true | Automated |
| 12 | EntitySelectorTests (6 tests) | ReadOnly/edit mode rendering, Sage label, MudAutocomplete | Automated |
| 13 | InlineChildEditorTests (7 tests) | Column headers, readonly, add/delete, empty state | Automated |
| 14 | RelatedCollectionTests (5 tests) | Collapse/expand, count badge, empty message | Automated |
| 15 | LinkableCollectionTests (5 tests) | Collapse/expand, search bar, override warning | Automated |
| 16 | NavMenuTests (4 tests) | Role-based nav visibility (Employee, Manager, HRAdmin, Executive) | Automated |

#### End-to-End Tests -- Playwright (140 tests)
[^ toc](#table-of-contents)

| # | Test | What it verifies | Automation |
|---|------|-----------------|------------|
| 1 | LoginTests (2) | L1-L2: JWT login and token storage | Automated |
| 2 | NavigationTests (2) | N1-N2: Sidebar links and role filtering | Automated |
| 3 | DashboardTests (2) | D1-D2: KPI cards with values | Automated |
| 4 | GoalCrudTests (7) | G1-G7: Goal CRUD and scoping | Automated |
| 5 | GoalListGridTests (10) | GL1-GL10: Grid search, filter, sort, pagination, export | Automated |
| 6 | EmployeeDirectoryTests (16) | E1-E4, ED1-ED12: Employee grid features | Automated |
| 7 | DepartmentTests (3) | DEP1-DEP3: Department tree and detail | Automated |
| 7a | DepartmentsControllerTests (5) | DEP4-DEP7, PERF1: Department role filtering, search | Automated |
| 7b | OrganogramControllerTests (1) | O32: DeptHead organogram scoping | Automated |
| 8 | AuthTests (8) | AA1-AA8: Role chips, switching, Sage field access | Automated |
| 9 | ClickToEditTests (12) | CE1-CE12: Full browser click-to-edit behavior | Automated |
| 10 | FormComponentTests (23) | FC1-FC9, FR1-FR7, FS1-FS9: Form patterns | Automated |
| 11 | DataSyncTests (4) | S1-S4: Import/export workflows | Automated |
| 12 | ImportEngineTests (28) | IE1-IE12, FK1-FK8, RM1-RM8: Import scenarios | Automated |
| 13 | OrganogramTests (17) | O1, O5, O7-O10, O14, O16, O22-O27, OA1-OA3, OA5 | Automated |
| 14 | PanelTests (6) | PF1-PF6: Panel resize, pin, persistence | Automated |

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

| # | Criteria | Automation |
|---|----------|------------|
| D1 | See KPI cards: Active Goals, Pending Reviews, Feedback Given, Action Items | Automated |
| D2 | Cards show placeholder values (data wiring comes in later phases) | Automated |

### Goals (`/goals`, `/goals/new`, `/goals/{id}`, `/goals/{id}/edit`)
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| G1 | View a table of all goals with status, type, progress %, and due date | Automated |
| G2 | Create a new goal with title, description, type, weight, due date, and key results | Automated |
| G3 | Edit an existing goal's fields | Automated |
| G4 | Update goal progress via manual slider or key result current values | Automated |
| G5 | Delete a goal with confirmation dialog | Automated |
| G6 | New goals default to Draft status | Automated |
| G7 | Logged-in user only sees goals scoped to them (own goals, or direct reports if manager) | Automated |

### Authentication & Authorization (`/login`, app bar)
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| AA1 | Login with email returns JWT with role claims | Automated |
| AA2 | Role chips displayed in app bar showing current roles | Automated |
| AA3 | Clicking a role chip switches active role -- UI re-renders with that role's permissions | Automated |
| AA4 | Active role persists across page reloads (sessionStorage) | Automated |
| AA5 | Clicking active chip again deactivates -- returns to all-roles mode | Automated |
| AA6 | HR Admin role enables Sage field editing with override warning | Automated |
| AA7 | Employee can edit own PhoneNumber and PreferredChannel (Self role) | Automated |
| AA8 | Non-HR-Admin sees Sage fields as read-only with "Synced from Sage" label | Automated |
| AA9 | Employee sees only own goals on `/goals` list | Automated |
| AA10 | Manager sees own + direct reports' goals on `/goals` list | Automated |
| AA11 | DeptHead sees all department goals on `/goals` list | Automated |
| AA12 | HRAdmin/Executive sees all goals on `/goals` list | Automated |
| AA13 | Employee sees only own profile on `/employees` list | Automated |
| AA14 | Manager sees own + direct reports on `/employees` list | Automated |
| AA15 | DeptHead sees department employees on `/employees` list | Automated |
| AA16 | HRAdmin/Executive sees all employees on `/employees` list | Automated |

### CRUD Form Components
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| FC1 | EntitySelector shows clickable link in view mode | Automated |
| FC2 | EntitySelector shows MudAutocomplete with rich preview in edit mode | Automated |
| FC3 | EntitySelector Sage override shows amber warning for HR Admin | Automated |
| FC4 | RelatedCollection shows expandable section with count badge, collapsed by default | Automated |
| FC5 | InlineChildEditor shows editable table with add/delete in edit mode | Automated |
| FC6 | InlineChildEditor per-column IsReadOnly respected (Goal KeyResults status-dependent) | Automated |
| FC7 | LinkableCollection shows search bar to link existing entities in edit mode | Automated |
| FC8 | LinkableCollection shows X button to unlink entities | Automated |
| FC9 | LinkableCollection respects role access (HR Admin for Sage-owned FKs) | Automated |

### GoalList Standard Grid (`/goals`)
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| GL1 | Search across title, employee, status, type | Automated |
| GL2 | Excel-style column filters on Status, Type, Employee | Automated |
| GL3 | Sortable columns | Automated |
| GL4 | Pagination (25 default, 10/25/50/100) | Automated |
| GL5 | Dense/comfortable toggle | Automated |
| GL6 | CSV export | Automated |
| GL7 | Quick actions (view, edit, delete) | Automated |
| GL8 | Progress bars with color coding | Automated |
| GL9 | Status defaults to Active filter | Automated |
| GL10 | Row click navigates to goal detail | Automated |

### Form Refactors
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| FR1 | Employee form uses .pms-form styling with compact two-column grid | Automated |
| FR2 | Employee Manager/Department show EntitySelector (HR Admin editable, others read-only) | Automated |
| FR3 | Employee DirectReports uses LinkableCollection (HR Admin can link/unlink) | Automated |
| FR4 | Employee Goals uses LinkableCollection | Automated |
| FR5 | Department Head uses EntitySelector with search (replaced MudSelect) | Automated |
| FR6 | Department Employees uses LinkableCollection (HR Admin) | Automated |
| FR7 | Goal ParentGoal visible and editable in Draft (was hidden) | Automated |
| FR8 | Goal KeyResults use InlineChildEditor | Pending |
| FR9 | Goal ChildGoals visible as RelatedCollection (was hidden) | Pending |
| FR10 | All Sage fields show "Synced from Sage" label consistently in view and edit modes | Pending |
| FR11 | Embedded mode works for Employee and Department (organogram panel) | Pending |

### Employee Directory (`/employees`, `/employees/{id}`)
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| E1 | View a searchable table of all active employees | Automated |
| E2 | See employee detail with Sage-synced fields (read-only) and PMS-owned fields (editable) | Automated |
| E3 | Edit PMS-owned fields: Role (multi-select), Phone, Preferred Channel | Automated |
| E4 | See employee's direct reports and goal summary | Automated |

### Departments (`/departments`, `/departments/{id}`)
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| DEP1 | View department tree on left, selected department detail on right | Automated |
| DEP2 | See department employees and head assignment | Automated |
| DEP3 | Edit department head assignment | Automated |
| DEP4 | Employee role sees only own department in list | Automated |
| DEP5 | Manager sees own + reports' departments | Automated |
| DEP6 | DeptHead sees own department subtree | Automated |
| DEP7 | HRAdmin/Executive sees all departments | Automated |

### Data Sync (`/admin/sync`)
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| S1 | **PMS Bulk Edit:** Export current employees as Excel, re-upload with changes, preview diff, apply | Automated |
| S2 | **Sage Import:** Upload Sage Excel export, preview creates/updates/deactivations, apply | Automated |
| S3 | View sync history with timestamps and change counts | Automated |
| S4 | Auto-detect file type (Sage vs PMS Bulk Edit) on upload | Automated |

### Login (`/login`)
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| L1 | Enter email, receive JWT token, stored in localStorage | Automated |
| L2 | Auth token attached to all subsequent API requests | Automated |

### Navigation
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| N1 | Sidebar shows grouped links: Dashboard, Goals, Directory, Data Sync | Automated |
| N2 | Role-based filtering: non-admin users don't see Admin section | Automated |

### Organogram (`/organogram`)
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| O1 | Organogram page loads and renders unified department/employee tree (d3-flextree) | Automated |
| O2 | Department cards show black background (#000000), gray border, AccountTree icon, name, head, headcount, sub-dept count | Automated |
| O3 | Employee cards show dark background (#1c2333), blue header (#3b82f6), name, title, direct reports count | Automated |
| O4 | Department heads have a Crown icon; regular employees have a People icon | Automated |
| O5 | Search bar finds employees and departments, zooms to selected result | Automated |
| O6 | Search results formatted: employees as "Name -- Title (Department)", departments as "Name (N employees)" | Automated |
| O7 | Breadcrumb trail accumulates on drill-down, clicking breadcrumb navigates back to that level | Automated |
| O8 | Click on node selects it (highlight border) and opens collapsible right detail panel | Automated |
| O9 | Detail panel embeds EmployeeDetail or DepartmentDetail form with in-place editing (Embedded=true) | Automated |
| O10 | Detail panel auto-opens on select, collapses on deselect or close button | Automated |
| O11 | Focus drill-down (magnifier icon) filters tree to node's subtree with accumulating breadcrumbs | Automated |
| O12 | Expand hierarchy (tree icon) recursively expands all children from the clicked node | Automated |
| O13 | Floating action icons (magnifier + expand) appear outside each node card | Automated |
| O14 | Organogram link appears in sidebar under Organisation group (with Directory; no Departments entry) | Automated |
| O15 | My Team widget on Dashboard links to /organogram | Automated |
| O16 | Loading state shows spinner while data loads | Automated |
| O17 | Error state shows alert with retry button when API fails | Manual |
| O18 | Chart is pannable and zoomable (mouse drag + scroll wheel) | Manual |
| O19 | Chart has white background with dark/thick connection lines (#4b5563, 2px) | Manual |
| O20 | Compact mode enabled for narrower subtrees | Manual |
| O21 | ResizeObserver handles chart resizing when detail panel opens/closes | Automated |
| O22 | Navigate to /organogram?highlight={id} auto-selects, expands ancestors, and centers on the employee | Automated |
| O23 | Three hover action icons appear above card on mouse hover (magnifier, tree, chevron) | Automated |
| O24 | Magnifier icon drills down to subtree with breadcrumb accumulation | Automated |
| O25 | Tree icon recursively expands full hierarchy + auto-fits | Automated |
| O26 | Chevron icon toggles next level (expand/collapse one level) | Automated |
| O27 | Double-click on card toggles next level | Automated |
| O28 | Selection shows amber background glow behind card (not overlay on top) | Automated |
| O29 | Works in Safari -- no foreignObject positioning bugs on click, select, expand | Manual |
| O30 | Works in Chrome -- all features functional | Manual |
| O31 | Clicked node positions at top 10% of viewport vertically, not center, leaving space below for detail panel and children | Automated |
| O32 | DeptHead organogram scoped to own department subtree | Automated |
| O33 | Native d3-org-chart expand/collapse button hidden on cards -- only custom hover action icons used for expand/collapse | Automated |

> **Manual-only organogram tests:** O17 (error state), O18 (pan/zoom feel), O19 (connection line styling), O20 (compact mode quality), O29 (Safari), O30 (Chrome) -- these are kept as manual tests because they involve subjective visual assessment, error injection, or browser-specific behaviors that are fragile/unreliable in automated testing.

#### HR Admin Only
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| OA1 | HR Admin can reassign manager and move department via detail panel or drag-and-drop | Automated |
| OA2 | "Reassign Manager" opens dialog with employee picker and Sage override warning | Automated |
| OA3 | "Move to Department" opens dialog with department picker and Sage override warning | Automated |
| OA4 | Drag-and-drop enabled for HR Admin (disabled for other roles) | Automated |
| OA5 | Successful reassignment refreshes the chart | Automated |

### Employee Directory Enhancements (`/employees`)
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| ED1 | Excel-style column filters on Department, Role, Channel, Status | Automated |
| ED2 | Sortable columns (click header to sort ascending/descending) | Automated |
| ED3 | Pagination with 25 default, options 10/25/50/100 | Automated |
| ED4 | Avatar initials column with consistent colours | Automated |
| ED5 | Manager column showing reporting line | Automated |
| ED6 | Channel indicator (Web/WhatsApp icons) | Automated |
| ED7 | Quick actions: View Profile, View Goals, View in Organogram | Automated |
| ED8 | CSV export of filtered results | Automated |
| ED9 | Dense/comfortable toggle | Automated |
| ED10 | Search across name, email, title, department, role | Automated |
| ED11 | Status defaults to Active filter | Automated |
| ED12 | "View in Organogram" navigates to /organogram?highlight={id} and highlights the employee | Automated |

### CRUD Entity Form Standard
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| FS1 | All entity forms use .pms-form CSS class with compact two-column grid layout | Automated |
| FS2 | Field labels use 11px uppercase gray style consistently | Automated |
| FS3 | Section dividers and headers follow standard styling | Automated |
| FS4 | EntitySelector shows clickable link in view mode, MudAutocomplete with rich preview in edit mode | Automated |
| FS5 | EntitySelector search fires after 2+ characters with debounce | Automated |
| FS6 | Sage-owned fields show "Synced from Sage" label for non-HR-Admin, editable with warning for HR Admin | Automated |
| FS7 | RelatedCollection shows count badge, collapsed by default, expands to clickable list | Automated |
| FS8 | InlineChildEditor shows editable table with add/delete in edit mode, read-only in view mode | Automated |
| FS9 | Goal.ParentGoal visible and editable in Draft status (was hidden) | Automated |
| FS10 | Goal.ChildGoals visible as RelatedCollection (was hidden) | Pending |
| FS11 | Department Head uses EntitySelector with search (replaces MudSelect dropdown) | Pending |
| FS12 | KeyResults use InlineChildEditor with per-column IsReadOnly for status-dependent editability | Pending |

### Click-to-Edit
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| CE1 | In view mode, no dashed underlines or edit affordances visible | Automated |
| CE2 | In edit mode, editable fields show dashed underline | Automated |
| CE3 | Hovering editable field shows pencil icon + blue background | Automated |
| CE4 | Clicking editable field transforms to inline input | Automated |
| CE5 | X button or Escape cancels inline edit | Automated |
| CE6 | Tab key moves to next editable field | Automated |
| CE7 | Modified fields show dirty indicator (filled circle) | Automated |
| CE8 | Save button persists all dirty fields in one API call | Automated |
| CE9 | Sage-owned fields show amber info tooltip instead of text labels | Automated |
| CE10 | ReadOnly fields display plain text (no dashed underline, no pencil) | Automated |
| CE11 | NavigateUrl fields show as clickable blue link in read-only mode | Automated |
| CE12 | Placeholder text shown in muted style when value is empty | Automated |

### Panel Features
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| PF1 | Draggable splitter resizes detail panel (400-800px) | Automated |
| PF2 | Pin toggle keeps panel open on chart clicks when pinned | Automated |
| PF3 | Unpinned panel auto-retracts on chart background click | Automated |
| PF4 | Panel width persisted in localStorage when pinned | Automated |
| PF5 | Panel header shows edit/save/cancel buttons for embedded forms | Automated |
| PF6 | Closing panel silently refreshes chart data without full reload | Automated |

### Organisation Section
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| OS1 | Sentence flow: "Title (job title) in Department (department) reports to Manager (manager)" | Pending |
| OS2 | Sage fields show amber info tooltip instead of text labels | Pending |
| OS3 | Department head warning dialog when moving head to different department | Pending |
| OS4 | Organisation section displays department name and manager name (not blank) | `OS4_Organisation_shows_department_and_manager` |

### ERD Updates
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| ERD1 | Sage-synced fields marked with <<sage>> stereotype in amber on ERD | Manual |
| ERD2 | Minimap viewport navigator in bottom-right corner | Manual |
| ERD3 | Minimap supports drag viewport, click-to-navigate, scroll-to-zoom | Manual |

---

## Acceptance Criteria -- Import Engine
[^ toc](#table-of-contents)

### Unified Import Engine (round-trip)
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| IE1 | Export spreadsheet contains both Employees and Departments sheets with current data | Automated |
| IE2 | Edit a department name in the exported spreadsheet, re-import, verify change applied | Automated |
| IE3 | Edit an employee field (e.g., Title, PhoneNumber) in spreadsheet, re-import, verify update | Automated |
| IE4 | Add a new employee row (no Id, no SageId) with FirstName/LastName/Email, re-import, verify created | Automated |
| IE5 | Add a new department row (no Id, no SageId) with Name, re-import, verify created | Automated |
| IE6 | Change an employee's DepartmentName column to a different department, re-import, verify department changed | Automated |
| IE7 | Change an employee's ManagerEmail column to a different manager, re-import, verify manager changed and ManagerChanges list includes it | Automated |
| IE8 | Leave a field blank for an existing employee, re-import, verify field is NOT cleared (blank = no change) | Automated |
| IE9 | Result summary counts (created/updated/deactivated/skipped) match actual changes | Automated |
| IE10 | Per-row errors reported with row label (e.g., "Employees row 5: ...") | Automated |
| IE11 | Partial failure: valid rows still apply when other rows have errors | Automated |
| IE12 | Mixed matching: rows with SageId match by SageId, rows with Id match by Id, rows with both use Id | Automated |

### Excel Export UX
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| EX1 | Employees sheet formatted as an Excel table with alternating row colours (TableStyleMedium9) | Manual |
| EX2 | Departments sheet formatted as an Excel table with alternating row colours | Manual |
| EX3 | Headers are frozen (first row stays visible when scrolling) on both sheets | Manual |
| EX4 | DepartmentName column (Employees) has dropdown data validation sourced from Lookups | Manual |
| EX5 | ManagerEmail column (Employees) has dropdown data validation sourced from Lookups | Manual |
| EX6 | HeadEmail column (Departments) has dropdown data validation sourced from Lookups | Manual |
| EX7 | ParentDepartmentName column (Departments) has dropdown data validation sourced from Lookups | Manual |
| EX8 | Role column has inline dropdown validation with Employee, Manager, DepartmentHead, HRAdmin, Executive | Manual |
| EX9 | PreferredChannel column has inline dropdown validation with Web, WhatsApp | Manual |
| EX10 | Status column has inline dropdown validation with Active, Inactive | Manual |
| EX11 | Inactive employee rows highlighted in light red via conditional formatting | Manual |
| EX12 | All header cells have comments explaining the column purpose | Manual |
| EX13 | Columns auto-sized to content width | Manual |
| EX14 | Hidden Lookups sheet contains sorted EmployeeEmails and DepartmentNames | Manual |
| EX15 | All dropdown validations use Warning error style (not Stop -- allows custom entry) | Manual |
| EX16 | Employees sheet is the active tab when file opens | Manual |

### FK Resolution
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| FK1 | DepartmentName resolves to department by case-insensitive name match | Automated |
| FK2 | ManagerEmail resolves to employee by case-insensitive email match | Automated |
| FK3 | HeadEmail resolves to employee by case-insensitive email match | Automated |
| FK4 | ParentDepartmentName resolves to department by case-insensitive name match | Automated |
| FK5 | Ambiguous department name (multiple matches) produces error, row not skipped | Automated |
| FK6 | Unknown email address produces error with the email in the message | Automated |
| FK7 | Unknown department name produces error with the name in the message | Automated |
| FK8 | Blank FK value leaves relationship unchanged (does not clear it) | Automated |

### Record Matching
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| RM1 | Employee matched by Id when Id column is populated | Automated |
| RM2 | Employee matched by SageEmployeeId when Id is blank but SageEmployeeId is present | Automated |
| RM3 | Employee created as new when neither Id nor SageEmployeeId matches existing records | Automated |
| RM4 | Department matched by Id when Id column is populated | Automated |
| RM5 | Department matched by SageDepartmentId when Id is blank but SageDepartmentId is present | Automated |
| RM6 | Department created as new when neither Id nor SageDepartmentId matches existing records | Automated |
| RM7 | New employee row missing FirstName, LastName, or Email is rejected with error | Automated |
| RM8 | New department row missing Name is rejected with error | Automated |

### Deactivation & Reactivation
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| DA1 | Setting Status=Inactive on an active employee soft-deletes them (IsDeleted=true, DeletedAt set) | Pending |
| DA2 | Setting Status=Active on a soft-deleted employee reactivates them (IsDeleted=false, DeletedAt cleared) | Pending |
| DA3 | Blank Status column leaves employee's active/deleted state unchanged | Pending |
| DA4 | Deactivated employees counted separately in result summary (EmployeesDeactivated) | Pending |
| DA5 | Preview shows "Deactivate" action for rows that will be soft-deleted | Pending |
| DA6 | Preview shows "Active -> Inactive" or "Inactive -> Active" in change details for status changes | Pending |

### Import Preview
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| IP1 | Employee changes grouped by action (New, Update, Deactivate, Unchanged) in expansion panel | Pending |
| IP2 | Department changes grouped by action (New, Update, Unchanged) in expansion panel | Pending |
| IP3 | Field-level diff detail shown for each changed record (e.g., 'Title: "Old" -> "New"') | Pending |
| IP4 | Manager changes shown in dedicated expansion panel with previous/new manager names | Pending |
| IP5 | Errors displayed in red alert banner at top of preview | Pending |
| IP6 | "Show/Hide N unchanged" toggle for unchanged employees and departments | Pending |
| IP7 | Summary chips show counts: +N new, ~N updated, -N deactivated, N unchanged | Pending |
| IP8 | "Confirm & Apply Changes" button opens confirmation dialog with change summary | Pending |
| IP9 | Errors in preview disable the "Confirm & Apply" button | Pending |
| IP10 | "Cancel" button clears preview state and selected file | Pending |

---

## Acceptance Criteria -- API
[^ toc](#table-of-contents)

| # | Endpoint | Criteria | Automation |
|---|----------|----------|------------|
| A1 | `POST /api/v1/auth/login` | Valid email -> 200 + JWT; invalid -> 401 | Pending |
| A2 | `GET /api/v1/goals` | Returns all non-deleted goals with employee name and KR count | Pending |
| A3 | `POST /api/v1/goals` | Creates goal + KRs -> 201; missing employee -> 400 | Automated |
| A4 | `GET /api/v1/goals/{id}` | Returns goal detail with KRs; not found -> 404 | Automated |
| A5 | `PUT /api/v1/goals/{id}` | Updates fields -> 204; not found -> 404 | Pending |
| A6 | `PUT /api/v1/goals/{id}/progress` | Updates manual % or KR values -> 204 | Pending |
| A7 | `DELETE /api/v1/goals/{id}` | Soft deletes -> 204 | Pending |
| A8 | `GET /api/v1/employees` | Returns all active employees with department info | Pending |
| A9 | `GET /api/v1/employees/{id}` | Returns employee detail with direct reports + goal count | Pending |
| A10 | `PUT /api/v1/employees/{id}` | Updates PMS-owned fields only -> 204 | Pending |
| A11 | `GET /api/v1/departments` | Returns flat department list with head/employee counts | Pending |
| A12 | `GET /api/v1/departments/{id}` | Returns department with employees + hierarchy | Pending |
| A13 | `PUT /api/v1/departments/{id}` | Updates head assignment -> 204 | Pending |
| A14 | `GET /api/v1/sync/summary` | Returns employee/dept counts + last sync timestamp | Pending |
| A15 | `GET /api/v1/sync/export` | Downloads Excel with both Employees and Departments sheets, formatted tables, dropdowns, and validation | Pending |
| A16 | `POST /api/v1/sync/preview` | Returns change preview with per-row diffs, manager changes, errors, and summary counts without applying | Pending |
| A17 | `POST /api/v1/sync/upload` | Applies import, records sync history -> 200 + result counts; errors -> 400 with result | Pending |
| A18 | `GET /api/v1/sync/history` | Paginated sync history with triggered-by name, per-entity counts, and status | Pending |
| A19 | `GET /api/v1/organogram` | Returns flat list of employee + department nodes with parent links, headcount, head flags | Pending |
| A20 | Any endpoint (no JWT) | Unauthenticated request returns 401 Unauthorized | Pending |
| A21 | `POST /api/v1/auth/login` | Login endpoint accessible without JWT (`[AllowAnonymous]`) | Pending |
| A22 | `GET /api/v1/goals` (Employee) | Returns only the logged-in employee's goals | Pending |
| A23 | `GET /api/v1/goals` (Manager) | Returns own + direct reports' goals | Pending |
| A24 | `GET /api/v1/goals` (HRAdmin) | Returns all goals | Pending |
| A25 | `GET /api/v1/employees` (Employee) | Returns only own profile | Pending |
| A26 | `GET /api/v1/employees` (Manager) | Returns own + direct reports | Pending |
| A27 | `GET /api/v1/employees` (HRAdmin) | Returns all employees | Pending |
| A28 | `GET /api/v1/sync/export` (non-HRAdmin) | Returns 403 Forbidden | Pending |
| A29 | `POST /api/v1/sync/preview` (non-HRAdmin) | Returns 403 Forbidden | Pending |
| A30 | `POST /api/v1/sync/upload` (non-HRAdmin) | Returns 403 Forbidden | Pending |
| A31 | `GET /api/v1/sync/history` (non-HRAdmin) | Returns 403 Forbidden | Pending |
| A32 | `PUT /api/v1/employees/{id}/reset-pin` (non-HRAdmin) | Returns 403 Forbidden | Pending |
| A33 | `PUT /api/v1/employees/{id}/unlock` (non-HRAdmin) | Returns 403 Forbidden | Pending |
| A34 | `PUT /api/v1/departments/{id}` (non-HRAdmin) | Returns 403 Forbidden for head update | Pending |
| PERF1 | `GET /api/v1/employees?search=` | Employee search queries database directly (not in-memory) | Automated |

---

## Acceptance Criteria -- WhatsApp
[^ toc](#table-of-contents)

| # | Flow | Criteria | Automation |
|---|------|----------|------------|
| W3 | PIN Auth | Phone number + 4-digit PIN authenticates employee | Automated |
| W4 | Webhook verification | WhatsApp Cloud API challenge/response handshake validates verify_token | Automated |
| SEC1 | Webhook Security | Webhook GET validates verify_token -- rejects mismatched tokens | Automated |
| SEC2 | Webhook Security | Webhook POST validates X-Hub-Signature-256 HMAC -- rejects unsigned payloads | Automated |
| SEC3 | Webhook Security | Webhook POST accepts correctly signed payloads | Automated |
| SEC4 | Webhook Security | ConversationSession.AuthToken is encrypted at rest | Automated |

### WhatsApp Conversation Flows
[^ toc](#table-of-contents)

| # | Flow | Criteria | Automation |
|---|------|----------|------------|
| WA-PIN | PIN Setup | First-time user sees welcoming prompt, 4-digit validation rejects non-numeric and wrong-length | Manual |
| WA-MENU | Main Menu | Main menu shows 3 reply buttons (Goals/Reviews/Feedback), accepts both tap and typed text ("1", "goals") | Manual |
| WA-GOALS | Goal Progress | Goal list displayed as List Message with progress %, Main Menu as last row, works even with 1-2 goals | Manual |
| WA-DETAIL | Goal Detail | Goal detail shows title, status, progress, due date; KRs listed with boolean as Complete/Incomplete; action list (Update/Back/Menu) | Manual |
| WA-UPDATE-SIMPLE | Simple Update | Goals without KRs prompt for 0-100 number, validates range, updates progress, returns to detail | Manual |
| WA-UPDATE-KR | KR Update | KR list shown for selection; numeric KRs prompt for number; boolean KRs show Yes/No reply buttons | Manual |
| WA-NAV | Navigation | "home" returns to main menu from any flow; "back" returns to previous flow; Main Menu row in every list | Manual |
| WA-STATUS | Status Notifications | Delivery/read receipt webhooks (no messages property) return 200 without errors or processing | Manual |

### WhatsApp Session Management
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| WS1 | WhatsApp messages create/resume a ConversationSession | Automated |
| WS2 | Sessions expire after 30 minutes of inactivity | Automated |
| WS3 | All WhatsApp messages logged to MessageLog | Automated |
| WS4 | First-time WhatsApp user prompted to set up PIN | Automated |
| WS5 | PIN required for sensitive actions (viewing goals, updating progress) | Automated |
| WS6 | Rate limiting on PIN attempts (lock after 3 failures for 15 minutes) | Automated |

### Notifications
[^ toc](#table-of-contents)

| # | Criteria | Automation |
|---|----------|------------|
| NT1 | Goal deadline reminder notification created 7 days before due date | Automated |
| NT2 | Notifications dispatched via WhatsApp for WhatsApp-preferred employees | Automated |
| NT3 | Failed notifications retried up to 3 times | Automated |
| NT4 | Notification status tracked (Pending -> Sent -> Delivered or Failed) | Automated |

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
