using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

// Force invariant culture so decimal separator is always "." in the report
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

// Criteria ID -> human-readable description (from T1 acceptance criteria)
var criteriaDescriptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    // Dashboard
    ["D1"] = "Dashboard shows KPI cards",
    ["D2"] = "Dashboard cards show placeholder values",

    // Goals
    ["G1"] = "View goals table with status, type, progress, due date",
    ["G2"] = "Create new goal with title, description, type",
    ["G3"] = "Edit an existing goal's fields",
    ["G4"] = "Update goal progress via slider or key results",
    ["G5"] = "Delete a goal with confirmation dialog",
    ["G6"] = "New goals default to Draft status",
    ["G7"] = "Logged-in user only sees goals scoped to them",

    // Authentication & Authorization
    ["AA1"] = "Login with email returns JWT with role claims",
    ["AA2"] = "Role chips displayed in app bar",
    ["AA3"] = "Clicking role chip switches active role",
    ["AA4"] = "Active role persists across page reloads",
    ["AA5"] = "Clicking active chip deactivates -- returns to all-roles mode",
    ["AA6"] = "HR Admin enables Sage field editing with override warning",
    ["AA7"] = "Employee can edit own PhoneNumber and PreferredChannel",
    ["AA8"] = "Non-HR-Admin sees Sage fields as read-only",
    ["AA9"] = "Employee sees only own goals",
    ["AA10"] = "Manager sees own + direct reports' goals",
    ["AA11"] = "DeptHead sees all department goals",
    ["AA12"] = "HRAdmin/Executive sees all goals",
    ["AA13"] = "Employee sees only own profile",
    ["AA14"] = "Manager sees own + direct reports",
    ["AA15"] = "DeptHead sees department employees",
    ["AA16"] = "HRAdmin/Executive sees all employees",

    // CRUD Form Components
    ["FC1"] = "EntitySelector shows clickable link in view mode",
    ["FC2"] = "EntitySelector shows MudAutocomplete in edit mode",
    ["FC3"] = "EntitySelector Sage override shows amber warning",
    ["FC4"] = "RelatedCollection shows expandable section with count badge",
    ["FC5"] = "InlineChildEditor shows editable table with add/delete",
    ["FC6"] = "InlineChildEditor per-column IsReadOnly respected",
    ["FC7"] = "LinkableCollection shows search bar to link entities",
    ["FC8"] = "LinkableCollection shows X button to unlink entities",
    ["FC9"] = "LinkableCollection respects role access",

    // GoalList Standard Grid
    ["GL1"] = "Search across title, employee, status, type",
    ["GL2"] = "Excel-style column filters on Status, Type, Employee",
    ["GL3"] = "Sortable columns",
    ["GL4"] = "Pagination (25 default, 10/25/50/100)",
    ["GL5"] = "Dense/comfortable toggle",
    ["GL6"] = "CSV export",
    ["GL7"] = "Quick actions (view, edit, delete)",
    ["GL8"] = "Progress bars with color coding",
    ["GL9"] = "Status defaults to Active filter",
    ["GL10"] = "Row click navigates to goal detail",

    // Form Refactors
    ["FR1"] = "Employee form uses .pms-form with compact two-column grid",
    ["FR2"] = "Employee Manager/Department show EntitySelector",
    ["FR3"] = "Employee DirectReports uses LinkableCollection",
    ["FR4"] = "Employee Goals uses LinkableCollection",
    ["FR5"] = "Department Head uses EntitySelector with search",
    ["FR6"] = "Department Employees uses LinkableCollection",
    ["FR7"] = "Goal ParentGoal visible and editable in Draft",
    ["FR8"] = "Goal KeyResults use InlineChildEditor",
    ["FR9"] = "Goal ChildGoals visible as RelatedCollection",
    ["FR10"] = "All Sage fields show Synced from Sage label consistently",
    ["FR11"] = "Embedded mode works for Employee and Department",

    // Employee Directory
    ["E1"] = "View searchable table of all active employees",
    ["E2"] = "Employee detail with Sage-synced and PMS-owned fields",
    ["E3"] = "Edit PMS-owned fields: Role, Phone, Preferred Channel",
    ["E4"] = "See employee's direct reports and goal summary",

    // Departments
    ["DEP1"] = "View department tree on left, detail on right",
    ["DEP2"] = "See department employees and head assignment",
    ["DEP3"] = "Edit department head assignment",
    ["DEP4"] = "Employee sees only own department",
    ["DEP5"] = "Manager sees own + reports' departments",
    ["DEP6"] = "DeptHead sees own department subtree",
    ["DEP7"] = "HRAdmin/Executive sees all departments",

    // Data Sync
    ["S1"] = "PMS Bulk Edit: export, re-upload, preview diff, apply",
    ["S2"] = "Sage Import: upload, preview, apply",
    ["S3"] = "View sync history with timestamps and change counts",
    ["S4"] = "Auto-detect file type (Sage vs PMS Bulk Edit)",

    // Login
    ["L1"] = "Enter email, receive JWT, stored in localStorage",
    ["L2"] = "Auth token attached to all subsequent API requests",

    // Navigation
    ["N1"] = "Sidebar shows grouped links",
    ["N2"] = "Role-based filtering: non-admin users don't see Admin section",

    // Organogram
    ["O1"] = "Organogram loads and renders unified department/employee tree",
    ["O2"] = "Department cards show black background, gray border, icons",
    ["O3"] = "Employee cards show dark background, blue header, name, title",
    ["O4"] = "Department heads have Crown icon; employees have People icon",
    ["O5"] = "Search bar finds employees and departments, zooms to result",
    ["O6"] = "Search results formatted with name, title, department",
    ["O7"] = "Breadcrumb trail accumulates on drill-down",
    ["O8"] = "Click on node selects it and opens detail panel",
    ["O9"] = "Detail panel embeds entity form with in-place editing",
    ["O10"] = "Detail panel auto-opens on select, collapses on deselect",
    ["O11"] = "Focus drill-down filters tree to node's subtree",
    ["O12"] = "Expand hierarchy recursively expands all children",
    ["O13"] = "Floating action icons appear outside each node card",
    ["O14"] = "Organogram link appears in sidebar under Organisation group",
    ["O15"] = "My Team widget on Dashboard links to /organogram",
    ["O16"] = "Loading state shows spinner while data loads",
    ["O17"] = "Error state shows alert with retry button",
    ["O18"] = "Chart is pannable and zoomable",
    ["O19"] = "Chart has white background with dark connection lines",
    ["O20"] = "Compact mode enabled for narrower subtrees",
    ["O21"] = "ResizeObserver handles chart resizing",
    ["O22"] = "Navigate to /organogram?highlight={id} auto-selects and centers",
    ["O23"] = "Three hover action icons appear above card on hover",
    ["O24"] = "Magnifier icon drills down to subtree",
    ["O25"] = "Tree icon recursively expands full hierarchy + auto-fits",
    ["O26"] = "Chevron icon toggles next level",
    ["O27"] = "Double-click on card toggles next level",
    ["O28"] = "Selection shows amber background glow behind card",
    ["O29"] = "Works in Safari",
    ["O30"] = "Works in Chrome",
    ["O31"] = "Clicked node positions at top 10% of viewport",
    ["O32"] = "DeptHead organogram scoped to own department subtree",
    ["O33"] = "Native expand button hidden on cards",

    // HR Admin Only (Organogram)
    ["OA1"] = "HR Admin can reassign manager and move department",
    ["OA2"] = "Reassign Manager opens dialog with employee picker",
    ["OA3"] = "Move to Department opens dialog with department picker",
    ["OA4"] = "Drag-and-drop enabled for HR Admin",
    ["OA5"] = "Successful reassignment refreshes the chart",

    // Employee Directory Enhancements
    ["ED1"] = "Excel-style column filters on Department, Role, Channel, Status",
    ["ED2"] = "Sortable columns",
    ["ED3"] = "Pagination with 25 default, options 10/25/50/100",
    ["ED4"] = "Avatar initials column with consistent colours",
    ["ED5"] = "Manager column showing reporting line",
    ["ED6"] = "Channel indicator (Web/WhatsApp icons)",
    ["ED7"] = "Quick actions: View Profile, Goals, Organogram",
    ["ED8"] = "CSV export of filtered results",
    ["ED9"] = "Dense/comfortable toggle",
    ["ED10"] = "Search across name, email, title, department, role",
    ["ED11"] = "Status defaults to Active filter",
    ["ED12"] = "View in Organogram navigates to /organogram?highlight={id}",

    // CRUD Entity Form Standard
    ["FS1"] = "All entity forms use .pms-form CSS class",
    ["FS2"] = "Field labels use 11px uppercase gray style",
    ["FS3"] = "Section dividers and headers follow standard styling",
    ["FS4"] = "EntitySelector shows link in view mode, autocomplete in edit",
    ["FS5"] = "EntitySelector search fires after 2+ characters with debounce",
    ["FS6"] = "Sage-owned fields show Synced from Sage label",
    ["FS7"] = "RelatedCollection shows count badge, collapsed by default",
    ["FS8"] = "InlineChildEditor shows editable/read-only table by mode",
    ["FS9"] = "Goal.ParentGoal visible and editable in Draft status",
    ["FS10"] = "Goal.ChildGoals visible as RelatedCollection",
    ["FS11"] = "Department Head uses EntitySelector with search",
    ["FS12"] = "KeyResults use InlineChildEditor with per-column IsReadOnly",

    // Click-to-Edit
    ["CE1"] = "View mode: no dashed underlines or edit affordances",
    ["CE2"] = "Edit mode: editable fields show dashed underline",
    ["CE3"] = "Hovering editable field shows pencil icon + blue background",
    ["CE4"] = "Clicking editable field transforms to inline input",
    ["CE5"] = "X button or Escape cancels inline edit",
    ["CE6"] = "Tab key moves to next editable field",
    ["CE7"] = "Modified fields show dirty indicator",
    ["CE8"] = "Save button persists all dirty fields in one API call",
    ["CE9"] = "Sage-owned fields show amber info tooltip",
    ["CE10"] = "ReadOnly fields display plain text",
    ["CE11"] = "NavigateUrl fields show as clickable blue link",
    ["CE12"] = "Placeholder text shown in muted style when empty",

    // Panel Features
    ["PF1"] = "Draggable splitter resizes detail panel (400-800px)",
    ["PF2"] = "Pin toggle keeps panel open on chart clicks",
    ["PF3"] = "Unpinned panel auto-retracts on chart background click",
    ["PF4"] = "Panel width persisted in localStorage when pinned",
    ["PF5"] = "Panel header shows edit/save/cancel buttons",
    ["PF6"] = "Closing panel silently refreshes chart data",

    // Organisation Section
    ["OS1"] = "Sentence flow: Title in Department reports to Manager",
    ["OS2"] = "Sage fields show amber info tooltip",
    ["OS3"] = "Department head warning dialog when moving head",
    ["OS4"] = "Organisation section displays department and manager",

    // ERD Updates
    ["ERD1"] = "Sage-synced fields marked with <<sage>> stereotype in amber",
    ["ERD2"] = "Minimap viewport navigator in bottom-right corner",
    ["ERD3"] = "Minimap supports drag, click-to-navigate, scroll-to-zoom",

    // Import Engine -- Unified
    ["IE1"] = "Export spreadsheet contains Employees and Departments sheets",
    ["IE2"] = "Edit department name in export, re-import, verify change",
    ["IE3"] = "Edit employee field in spreadsheet, re-import, verify update",
    ["IE4"] = "Add new employee row, re-import, verify created",
    ["IE5"] = "Add new department row, re-import, verify created",
    ["IE6"] = "Change employee DepartmentName, re-import, verify changed",
    ["IE7"] = "Change employee ManagerEmail, re-import, verify changed",
    ["IE8"] = "Blank field for existing employee does not clear it",
    ["IE9"] = "Result summary counts match actual changes",
    ["IE10"] = "Per-row errors reported with row label",
    ["IE11"] = "Partial failure: valid rows still apply",
    ["IE12"] = "Mixed matching: SageId, Id, or both",

    // Excel Export UX
    ["EX1"] = "Employees sheet formatted as Excel table with alternating rows",
    ["EX2"] = "Departments sheet formatted as Excel table",
    ["EX3"] = "Headers frozen on both sheets",
    ["EX4"] = "DepartmentName dropdown from Lookups",
    ["EX5"] = "ManagerEmail dropdown from Lookups",
    ["EX6"] = "HeadEmail dropdown from Lookups",
    ["EX7"] = "ParentDepartmentName dropdown from Lookups",
    ["EX8"] = "Role column has inline dropdown validation",
    ["EX9"] = "PreferredChannel column has inline dropdown validation",
    ["EX10"] = "Status column has inline dropdown validation",
    ["EX11"] = "Inactive employee rows highlighted in light red",
    ["EX12"] = "All header cells have comments explaining the column",
    ["EX13"] = "Columns auto-sized to content width",
    ["EX14"] = "Hidden Lookups sheet with sorted emails and department names",
    ["EX15"] = "All dropdown validations use Warning error style",
    ["EX16"] = "Employees sheet is active tab when file opens",

    // FK Resolution
    ["FK1"] = "DepartmentName resolves by case-insensitive name match",
    ["FK2"] = "ManagerEmail resolves by case-insensitive email match",
    ["FK3"] = "HeadEmail resolves by case-insensitive email match",
    ["FK4"] = "ParentDepartmentName resolves by case-insensitive name match",
    ["FK5"] = "Ambiguous department name produces error",
    ["FK6"] = "Unknown email address produces error",
    ["FK7"] = "Unknown department name produces error",
    ["FK8"] = "Blank FK value leaves relationship unchanged",

    // Record Matching
    ["RM1"] = "Employee matched by Id when Id is populated",
    ["RM2"] = "Employee matched by SageEmployeeId when Id is blank",
    ["RM3"] = "Employee created when neither Id nor SageId matches",
    ["RM4"] = "Department matched by Id when Id is populated",
    ["RM5"] = "Department matched by SageDepartmentId when Id is blank",
    ["RM6"] = "Department created when neither Id nor SageId matches",
    ["RM7"] = "New employee missing required fields is rejected",
    ["RM8"] = "New department missing Name is rejected",

    // Deactivation & Reactivation
    ["DA1"] = "Status=Inactive soft-deletes active employee",
    ["DA2"] = "Status=Active reactivates soft-deleted employee",
    ["DA3"] = "Blank Status leaves employee state unchanged",
    ["DA4"] = "Deactivated employees counted separately in summary",
    ["DA5"] = "Preview shows Deactivate action for soft-delete rows",
    ["DA6"] = "Preview shows status change details",

    // Import Preview
    ["IP1"] = "Employee changes grouped by action in expansion panel",
    ["IP2"] = "Department changes grouped by action",
    ["IP3"] = "Field-level diff detail shown for each changed record",
    ["IP4"] = "Manager changes shown in dedicated expansion panel",
    ["IP5"] = "Errors displayed in red alert banner",
    ["IP6"] = "Show/Hide N unchanged toggle",
    ["IP7"] = "Summary chips show counts",
    ["IP8"] = "Confirm & Apply opens confirmation dialog",
    ["IP9"] = "Errors disable the Confirm & Apply button",
    ["IP10"] = "Cancel button clears preview state",

    // API Criteria
    ["A1"] = "POST /api/v1/auth/login: valid -> 200 + JWT; invalid -> 401",
    ["A2"] = "GET /api/v1/goals: returns all non-deleted goals",
    ["A3"] = "POST /api/v1/goals: creates goal + KRs -> 201",
    ["A4"] = "GET /api/v1/goals/{id}: returns detail or 404",
    ["A5"] = "PUT /api/v1/goals/{id}: updates fields -> 204",
    ["A6"] = "PUT /api/v1/goals/{id}/progress: updates progress -> 204",
    ["A7"] = "DELETE /api/v1/goals/{id}: soft deletes -> 204",
    ["A8"] = "GET /api/v1/employees: returns all active employees",
    ["A9"] = "GET /api/v1/employees/{id}: returns employee detail",
    ["A10"] = "PUT /api/v1/employees/{id}: updates PMS-owned fields",
    ["A11"] = "GET /api/v1/departments: returns flat department list",
    ["A12"] = "GET /api/v1/departments/{id}: returns department with hierarchy",
    ["A13"] = "PUT /api/v1/departments/{id}: updates head assignment",
    ["A14"] = "GET /api/v1/sync/summary: returns counts + last sync",
    ["A15"] = "GET /api/v1/sync/export: downloads formatted Excel",
    ["A16"] = "POST /api/v1/sync/preview: returns change preview",
    ["A17"] = "POST /api/v1/sync/upload: applies import -> 200",
    ["A18"] = "GET /api/v1/sync/history: paginated sync history",
    ["A19"] = "GET /api/v1/organogram: returns flat node list",
    ["A20"] = "Unauthenticated request returns 401",
    ["A21"] = "Login endpoint accessible without JWT",
    ["A22"] = "GET /api/v1/goals (Employee): returns only own goals",
    ["A23"] = "GET /api/v1/goals (Manager): returns own + reports' goals",
    ["A24"] = "GET /api/v1/goals (HRAdmin): returns all goals",
    ["A25"] = "GET /api/v1/employees (Employee): returns only own profile",
    ["A26"] = "GET /api/v1/employees (Manager): returns own + reports",
    ["A27"] = "GET /api/v1/employees (HRAdmin): returns all employees",
    ["A28"] = "GET /api/v1/sync/export (non-HRAdmin): returns 403",
    ["A29"] = "POST /api/v1/sync/preview (non-HRAdmin): returns 403",
    ["A30"] = "POST /api/v1/sync/upload (non-HRAdmin): returns 403",
    ["A31"] = "GET /api/v1/sync/history (non-HRAdmin): returns 403",
    ["A32"] = "PUT /api/v1/employees/{id}/reset-pin (non-HRAdmin): returns 403",
    ["A33"] = "PUT /api/v1/employees/{id}/unlock (non-HRAdmin): returns 403",
    ["A34"] = "PUT /api/v1/departments/{id} (non-HRAdmin): returns 403",
    ["PERF1"] = "Employee search queries database directly",

    // WhatsApp
    ["W3"] = "Phone number + 4-digit PIN authenticates employee",
    ["W4"] = "WhatsApp Cloud API challenge/response handshake",
    ["SEC1"] = "Webhook GET validates verify_token",
    ["SEC2"] = "Webhook POST validates HMAC signature",
    ["SEC3"] = "Webhook POST accepts correctly signed payloads",
    ["SEC4"] = "ConversationSession.AuthToken encrypted at rest",

    // WhatsApp Conversation Flows
    ["WA-PIN"] = "PIN setup flow on real WhatsApp device",
    ["WA-MENU"] = "Main menu reply buttons render correctly on phone",
    ["WA-GOALS"] = "Goal list message renders on phone",
    ["WA-DETAIL"] = "Goal detail with KRs renders on phone",
    ["WA-UPDATE-SIMPLE"] = "Simple progress update flow on phone",
    ["WA-UPDATE-KR"] = "KR update with boolean Yes/No on phone",
    ["WA-NAV"] = "Home/back navigation works on phone",
    ["WA-STATUS"] = "Status notifications don't cause errors",

    // WhatsApp Session Management
    ["WS1"] = "WhatsApp messages create/resume a ConversationSession",
    ["WS2"] = "Sessions expire after 30 minutes of inactivity",
    ["WS3"] = "All WhatsApp messages logged to MessageLog",
    ["WS4"] = "First-time WhatsApp user prompted to set up PIN",
    ["WS5"] = "PIN required for sensitive actions",
    ["WS6"] = "Rate limiting on PIN attempts (lock after 3 failures)",

    // Notifications
    ["NT1"] = "Goal deadline reminder created 7 days before due date",
    ["NT2"] = "Notifications dispatched via WhatsApp",
    ["NT3"] = "Failed notifications retried up to 3 times",
    ["NT4"] = "Notification status tracked (Pending -> Sent -> Delivered/Failed)",
};

if (args.Length < 4)
{
    Console.Error.WriteLine("Usage: ReportGenerator <results-base-dir> <output-file> <commit> <date>");
    Console.Error.WriteLine("  results-base-dir: parent of tier1/ and tier2/ subdirectories");
    return 1;
}

var resultsBaseDir = args[0];
var outputFile = args[1];
var commit = args[2];
var date = args[3];

var tier1Dir = Path.Combine(resultsBaseDir, "tier1");
var tier2Dir = Path.Combine(resultsBaseDir, "tier2");
var tier2Ran = Directory.Exists(tier2Dir) && Directory.GetFiles(tier2Dir, "*.trx").Length > 0;

// Parse all TRX files from each tier directory
var tier1Results = ParseAllTrx(tier1Dir);
var tier2Results = tier2Ran ? ParseAllTrx(tier2Dir) : [];

// Generate report
var sb = new StringBuilder();

sb.AppendLine($"# Test Report -- {date} (commit {commit})");
sb.AppendLine();

// Table of Contents
sb.AppendLine("## Table of Contents");
sb.AppendLine();
sb.AppendLine("- [Summary](#summary)");
sb.AppendLine("- [Criteria Coverage](#criteria-coverage)");
sb.AppendLine("- [Internal Tests](#internal-tests)");
sb.AppendLine("- [All Tests](#all-tests)");
sb.AppendLine("- [Failures](#failures)");
sb.AppendLine("- [Manual Verification](#manual-verification)");
sb.AppendLine("- [Coverage Notes](#coverage-notes)");
sb.AppendLine("- [Version History](#version-history)");
sb.AppendLine();
sb.AppendLine("---");
sb.AppendLine();

// Summary table
var tier1Passed = tier1Results.Count(r => r.Outcome == "Passed");
var tier1Failed = tier1Results.Count(r => r.Outcome == "Failed");
var tier1Total = tier1Results.Count;
var tier1Duration = tier1Results.Sum(r => r.Duration.TotalSeconds);

var tier2Passed = tier2Results.Count(r => r.Outcome == "Passed");
var tier2Failed = tier2Results.Count(r => r.Outcome == "Failed");
var tier2Total = tier2Results.Count;
var tier2Duration = tier2Results.Sum(r => r.Duration.TotalSeconds);

var totalPassed = tier1Passed + tier2Passed;
var totalFailed = tier1Failed + tier2Failed;
var totalTotal = tier1Total + tier2Total;

sb.AppendLine("## Summary");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();
sb.AppendLine("| Tier | Passed | Failed | Total | Duration |");
sb.AppendLine("|------|--------|--------|-------|----------|");
sb.AppendLine($"| Tier 1: Unit/Integration | {tier1Passed} | {tier1Failed} | {tier1Total} | {FormatDuration(tier1Duration)} |");

if (tier2Ran)
    sb.AppendLine($"| Tier 2: E2E (Playwright) | {tier2Passed} | {tier2Failed} | {tier2Total} | {FormatDuration(tier2Duration)} |");
else
    sb.AppendLine("| Tier 2: E2E (Playwright) | -- | -- | -- | (skipped) |");

// Criteria Coverage -- split into mapped and internal (pre-compute for summary)
var allResults = tier1Results.Concat(tier2Results).ToList();
var mapped = allResults
    .Select(r => new { Result = r, CriteriaId = ExtractCriteriaId(r.TestName) })
    .ToList();

var withCriteria = mapped
    .Where(x => x.CriteriaId != null)
    .OrderBy(x => x.CriteriaId, StringComparer.OrdinalIgnoreCase)
    .ThenBy(x => x.Result.TestName)
    .ToList();

var internalTests = mapped
    .Where(x => x.CriteriaId == null)
    .OrderBy(x => x.Result.TestName)
    .ToList();

sb.AppendLine($"| **Total** | **{totalPassed}** | **{totalFailed}** | **{totalTotal}** | **{FormatDuration(tier1Duration + tier2Duration)}** |");
sb.AppendLine();
sb.AppendLine($"| | Mapped to criteria | Internal | |");
sb.AppendLine($"| | {withCriteria.Count} | {internalTests.Count} | |");
sb.AppendLine();
sb.AppendLine("---");
sb.AppendLine();

if (withCriteria.Count > 0)
{
    sb.AppendLine("## Criteria Coverage");
    sb.AppendLine();
    sb.AppendLine("[^ toc](#table-of-contents)");
    sb.AppendLine();
    sb.AppendLine("| Criteria | Description | Test | Result | Duration |");
    sb.AppendLine("|----------|-------------|------|--------|----------|");

    foreach (var item in withCriteria)
    {
        var shortName = ShortenTestName(item.Result.TestName);
        var icon = item.Result.Outcome == "Passed" ? "PASS" : "FAIL";
        var desc = criteriaDescriptions.TryGetValue(item.CriteriaId!, out var d) ? d : "";
        sb.AppendLine($"| {item.CriteriaId} | {desc} | {shortName} | {icon} | {FormatTestDuration(item.Result.Duration)} |");
    }
    sb.AppendLine();
    sb.AppendLine("---");
    sb.AppendLine();
}

// Internal Tests section
if (internalTests.Count > 0)
{
    sb.AppendLine("## Internal Tests");
    sb.AppendLine();
    sb.AppendLine("[^ toc](#table-of-contents)");
    sb.AppendLine();
    sb.AppendLine($"Infrastructure and quality tests that verify internal behavior but don't map to acceptance criteria ({internalTests.Count} tests).");
    sb.AppendLine();
    sb.AppendLine("| Test | Result | Duration |");
    sb.AppendLine("|------|--------|----------|");

    foreach (var item in internalTests)
    {
        var shortName = ShortenTestName(item.Result.TestName);
        var icon = item.Result.Outcome == "Passed" ? "PASS" : "FAIL";
        sb.AppendLine($"| {shortName} | {icon} | {FormatTestDuration(item.Result.Duration)} |");
    }
    sb.AppendLine();
    sb.AppendLine("---");
    sb.AppendLine();
}

// All tests table (grouped by project)
sb.AppendLine("## All Tests");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();

var byProject = allResults
    .GroupBy(r => ExtractProject(r.TestName))
    .OrderBy(g => g.Key);

foreach (var group in byProject)
{
    var projPassed = group.Count(r => r.Outcome == "Passed");
    var projTotal = group.Count();
    var projStatus = projPassed == projTotal ? "all passed" : $"{projTotal - projPassed} failed";
    sb.AppendLine($"### {group.Key} ({projPassed}/{projTotal} {projStatus})");
    sb.AppendLine();
    sb.AppendLine("[^ toc](#table-of-contents)");
    sb.AppendLine();
    sb.AppendLine("| Test | Criteria | Result | Duration |");
    sb.AppendLine("|------|----------|--------|----------|");

    foreach (var r in group.OrderBy(r => r.TestName))
    {
        var shortName = ShortenTestName(r.TestName);
        var icon = r.Outcome == "Passed" ? "PASS" : "FAIL";
        var cid = ExtractCriteriaId(r.TestName);
        string criteriaCell;
        if (cid != null)
        {
            var desc = criteriaDescriptions.TryGetValue(cid, out var d) ? $"{cid}: {d}" : cid;
            criteriaCell = $"*{desc}*";
        }
        else
        {
            criteriaCell = "*[INTERNAL] Infrastructure/quality test*";
        }
        sb.AppendLine($"| {shortName} | {criteriaCell} | {icon} | {FormatTestDuration(r.Duration)} |");
    }
    sb.AppendLine();
}

sb.AppendLine("---");
sb.AppendLine();

// Failures section
var failures = allResults.Where(r => r.Outcome == "Failed").ToList();
sb.AppendLine("## Failures");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();

if (failures.Count > 0)
{
    sb.AppendLine("| Test | Error |");
    sb.AppendLine("|------|-------|");
    foreach (var f in failures)
    {
        var shortName = ShortenTestName(f.TestName);
        var error = SanitizeForMarkdown(f.ErrorMessage ?? "(no error message)");
        if (error.Length > 200)
            error = error[..200] + "...";
        sb.AppendLine($"| {shortName} | {error} |");
    }
}
else
{
    sb.AppendLine("No failures.");
}
sb.AppendLine();
sb.AppendLine("---");
sb.AppendLine();

// Manual Verification
sb.AppendLine("## Manual Verification");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();
sb.AppendLine("The following criteria require manual testing. Update the Status column after verification.");
sb.AppendLine();
sb.AppendLine("| Criteria | Description | Status | Tested By | Date | Notes |");
sb.AppendLine("|----------|-------------|--------|-----------|------|-------|");
sb.AppendLine("| WA-PIN | PIN setup flow on real WhatsApp device | Pending | | | |");
sb.AppendLine("| WA-MENU | Main menu reply buttons render correctly on phone | Pending | | | |");
sb.AppendLine("| WA-GOALS | Goal list message renders on phone | Pending | | | |");
sb.AppendLine("| WA-DETAIL | Goal detail with KRs renders on phone | Pending | | | |");
sb.AppendLine("| WA-UPDATE-SIMPLE | Simple progress update flow on phone | Pending | | | |");
sb.AppendLine("| WA-UPDATE-KR | KR update with boolean Yes/No on phone | Pending | | | |");
sb.AppendLine("| WA-NAV | Home/back navigation works on phone | Pending | | | |");
sb.AppendLine("| WA-STATUS | Status notifications don't cause errors | Pending | | | |");
sb.AppendLine("| EX1-EX16 | Excel export: tables, dropdowns, formatting, headers | Pending | | | |");
sb.AppendLine();
sb.AppendLine("---");
sb.AppendLine();

// Coverage gap analysis
var mappedCriteria = withCriteria
    .Select(x => x.CriteriaId!)
    .Distinct()
    .ToHashSet();

sb.AppendLine("## Coverage Notes");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();
sb.AppendLine($"- **Mapped criteria:** {mappedCriteria.Count} distinct criteria IDs found in test names");
sb.AppendLine($"- **Internal tests:** {internalTests.Count} infrastructure/quality tests (no criteria prefix)");
sb.AppendLine($"- **Criteria tests:** {withCriteria.Count} tests mapped to acceptance criteria");
sb.AppendLine($"- **Test projects:** {byProject.Count()}");
sb.AppendLine($"- **Report generated:** {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
sb.AppendLine();
sb.AppendLine("---");
sb.AppendLine();

// Version History
sb.AppendLine("## Version History");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();
sb.AppendLine("| Version | Date | Summary |");
sb.AppendLine("|---------|------|---------|");
sb.AppendLine($"| 1.0 | {date} | Initial automated test run (commit {commit}) |");
sb.AppendLine();

File.WriteAllText(outputFile, sb.ToString());
Console.WriteLine($"Report written: {outputFile}");
Console.WriteLine($"  Tier 1: {tier1Passed}/{tier1Total} passed");
if (tier2Ran)
    Console.WriteLine($"  Tier 2: {tier2Passed}/{tier2Total} passed");
Console.WriteLine($"  Criteria mapped: {mappedCriteria.Count}");
Console.WriteLine($"  Internal tests: {internalTests.Count}");

return 0;

// --- Helpers ---

static List<TestResult> ParseAllTrx(string directory)
{
    var results = new List<TestResult>();
    if (!Directory.Exists(directory)) return results;

    foreach (var file in Directory.GetFiles(directory, "*.trx"))
    {
        results.AddRange(ParseTrx(file));
    }
    return results;
}

static List<TestResult> ParseTrx(string path)
{
    var results = new List<TestResult>();
    var doc = XDocument.Load(path);
    var ns = doc.Root?.GetDefaultNamespace() ?? XNamespace.None;

    var unitTestResults = doc.Descendants(ns + "UnitTestResult");
    foreach (var el in unitTestResults)
    {
        var testName = el.Attribute("testName")?.Value ?? "";
        var outcome = el.Attribute("outcome")?.Value ?? "Unknown";
        var durationStr = el.Attribute("duration")?.Value;

        TimeSpan duration = TimeSpan.Zero;
        if (durationStr != null)
            TimeSpan.TryParse(durationStr, out duration);

        string? errorMessage = null;
        var errorInfo = el.Descendants(ns + "ErrorInfo").FirstOrDefault();
        if (errorInfo != null)
        {
            errorMessage = errorInfo.Element(ns + "Message")?.Value;
        }

        results.Add(new TestResult(testName, outcome, duration, errorMessage));
    }

    return results;
}

static string? ExtractCriteriaId(string testName)
{
    // Test names from TRX: PMS.xxx.Tests.TestClass.MethodName
    var methodName = testName.Split('.').Last();

    // Pattern: PREFIX_rest where prefix is 1-4 uppercase letters + 1-3 digits
    // Matches: AA2_, G1_, GL10_, CE12_, D1_, FR1_, FC1_, etc.
    var match = Regex.Match(methodName, @"^([A-Z]{1,4}\d{1,3})_");
    if (match.Success) return match.Groups[1].Value;

    // WA prefix patterns: WA_UPDATE_SIMPLE_xxx -> WA-UPDATE-SIMPLE, WA_PIN_xxx -> WA-PIN
    // Match multi-part WA prefixes first (e.g., WA_UPDATE_SIMPLE, WA_UPDATE_KR)
    var waMultiMatch = Regex.Match(methodName, @"^WA_(UPDATE_(?:SIMPLE|KR))_");
    if (waMultiMatch.Success) return $"WA-{waMultiMatch.Groups[1].Value.Replace('_', '-')}";

    // Single-part WA prefixes (WA_MENU, WA_GOALS, WA_NAV, WA_DETAIL, WA_STATUS)
    var waMatch = Regex.Match(methodName, @"^WA_([A-Z][A-Z0-9]*)_");
    if (waMatch.Success) return $"WA-{waMatch.Groups[1].Value}";

    // BUG prefix: BUG3_something -> BUG-3
    var bugMatch = Regex.Match(methodName, @"^BUG(\d+)_");
    if (bugMatch.Success) return $"BUG-{bugMatch.Groups[1].Value}";

    return null; // unmapped
}

static string ExtractProject(string testName)
{
    // PMS.Domain.Tests.Entities.GoalTests.Method -> PMS.Domain.Tests
    var parts = testName.Split('.');
    // Find the segment ending in "Tests"
    for (int i = 0; i < parts.Length; i++)
    {
        if (parts[i] == "Tests" && i >= 1)
            return string.Join(".", parts[..( i + 1)]);
    }
    // Fallback: first 3 segments
    return parts.Length >= 3 ? string.Join(".", parts[..3]) : testName;
}

static string ShortenTestName(string fullName)
{
    // PMS.Domain.Tests.Entities.GoalTests.New_goal_defaults_to_Draft_status
    // -> GoalTests.New_goal_defaults_to_Draft_status
    var parts = fullName.Split('.');
    if (parts.Length >= 2)
        return string.Join(".", parts[^2..]);
    return fullName;
}

static string FormatDuration(double seconds)
{
    if (seconds < 1) return $"{seconds * 1000:F0}ms";
    if (seconds < 60) return $"{seconds:F1}s";
    return $"{seconds / 60:F1}m";
}

static string FormatTestDuration(TimeSpan duration)
{
    if (duration.TotalSeconds < 1) return $"{duration.TotalMilliseconds:F0}ms";
    return $"{duration.TotalSeconds:F1}s";
}

static string SanitizeForMarkdown(string text)
{
    return text
        .Replace("\r\n", " ")
        .Replace("\n", " ")
        .Replace("|", "\\|")
        .Trim();
}

record TestResult(string TestName, string Outcome, TimeSpan Duration, string? ErrorMessage);
