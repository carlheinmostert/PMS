# Organogram Feature — Design Spec

## Version History

| Date | Summary |
|------|---------|
| 2026-03-21 | Initial spec: combined view, semantic zoom, d3-org-chart integration, access control, context menu, search, drag-and-drop management |

## Table of Contents

- [Version History](#version-history)
- [Overview](#overview)
- [Goals](#goals)
- [Non-Goals](#non-goals)
- [Reporting Structure Explained](#reporting-structure-explained)
  - [ManagerId vs HeadId](#managerid-vs-headid)
  - [Multi-Level Hierarchy Within a Department](#multi-level-hierarchy-within-a-department)
- [Architecture](#architecture)
  - [Tech Stack](#tech-stack)
  - [Component Structure](#component-structure)
  - [Data Flow](#data-flow)
- [Organogram Views](#organogram-views)
  - [Zoomed-Out View (Departments)](#zoomed-out-view-departments)
  - [Zoomed-In View (Employees)](#zoomed-in-view-employees)
  - [Zoom Transitions](#zoom-transitions)
  - [Cross-Department Reporting Lines](#cross-department-reporting-lines)
- [Node Card Designs](#node-card-designs)
  - [Department Card](#department-card)
  - [Employee Card](#employee-card)
- [Access Control](#access-control)
  - [Role-Based Visibility](#role-based-visibility)
  - [Scoped View for Regular Employees](#scoped-view-for-regular-employees)
- [Interactions](#interactions)
  - [Context Menu](#context-menu)
  - [Drag-and-Drop Management (HR Admin)](#drag-and-drop-management-hr-admin)
  - [Search](#search)
- [Navigation Integration](#navigation-integration)
  - [Sidebar Placement](#sidebar-placement)
  - [My Team Dashboard Widget](#my-team-dashboard-widget)
- [API Design](#api-design)
  - [Organogram Endpoint](#organogram-endpoint)
  - [Node Data Shape](#node-data-shape)
- [Technical Implementation](#technical-implementation)
  - [Library Loading](#library-loading)
  - [JS Interop Layer](#js-interop-layer)
  - [Blazor Wrapper Component](#blazor-wrapper-component)
- [Audit & Security](#audit--security)
- [States and Error Handling](#states-and-error-handling)
- [Design Decisions](#design-decisions)
  - [Graduating Department Hierarchy from Parking Lot](#graduating-department-hierarchy-from-parking-lot)
  - [Sage Field Ownership and Drag-and-Drop](#sage-field-ownership-and-drag-and-drop)

## Overview [↑](#table-of-contents)

An interactive organogram (organisation chart) for the PMS, visualising the department hierarchy and employee reporting structure in a single combined view. Uses semantic zoom to handle a workforce of 500–1000+ employees: departments shown at the overview level, with drill-down into individual employees and their manager→subordinate reporting chains.

Built with d3-org-chart (via JavaScript interop) inside a Blazor WASM wrapper component. The organogram is a working tool — not just a viewer — with context-menu navigation for all users and drag-and-drop reassignment for HR Admins.

## Goals [↑](#table-of-contents)

- Visualise the full department hierarchy and employee reporting tree in one view
- Make the reporting structure (who reviews whom) immediately clear
- Handle 500–1000+ employees with smooth performance
- Provide quick navigation to employee profiles, goals, and teams
- Enable HR Admins to reassign managers and move employees between departments directly on the chart

## Non-Goals [↑](#table-of-contents)

- Export to PDF/PNG (may be added later)
- Historical org chart snapshots (not tracking how the org looked at a past date)
- WhatsApp channel access to the organogram (web only)
- Editing department structure (departments are synced from Sage)

## Reporting Structure Explained [↑](#table-of-contents)

### ManagerId vs HeadId [↑](#table-of-contents)

The PMS data model has two relationships that are often confused. Understanding the distinction is essential for how the organogram works and how performance reviews are assigned.

| Relationship | Purpose | Drives |
|---|---|---|
| `Employee.ManagerId` → `Employee` | Who manages this person's **performance** | Organogram hierarchy, review assignments, "View Team" |
| `Department.HeadId` → `Employee` | Who **leads** this department (structural/admin role) | Department card display, admin purposes |

`ManagerId` is the single foreign key that creates the reporting tree. It determines:
- Who appears as someone's manager on the organogram
- Who is assigned to review this person's performance
- Who sees this person in their "View Team" scope

`HeadId` is a structural designation on the department. The department head is typically also the manager of the team leads within that department, but the two concepts are independent in the data model.

### Multi-Level Hierarchy Within a Department [↑](#table-of-contents)

A single department can contain multiple levels of reporting hierarchy via `ManagerId`. This is common in larger departments:

```
Engineering Department (HeadId → Sarah Chen)
│
├── Sarah Chen (Dept Head, Role: DeptHead)
│   ├── James Nkosi (Team Lead, Role: Manager)
│   │   ├── Sipho Dlamini (Developer, Role: Employee)      ← ManagerId → James
│   │   ├── Lindiwe Khumalo (Developer, Role: Employee)    ← ManagerId → James
│   │   └── Bongani Zulu (Developer, Role: Employee)       ← ManagerId → James
│   │
│   └── Thandi Moyo (Team Lead, Role: Manager)
│       ├── Pieter van Wyk (QA, Role: Employee)            ← ManagerId → Thandi
│       └── Naledi Molefe (QA, Role: Employee)             ← ManagerId → Thandi
```

**Performance management flow:** Sarah reviews James and Thandi. James reviews Sipho, Lindiwe, and Bongani. Thandi reviews Pieter and Naledi. The `ManagerId` chain is the review chain.

This means the organogram's "View Team" feature, when clicked on James, shows James → Sipho, Lindiwe, Bongani. It follows the `ManagerId` tree, not department membership.

## Architecture [↑](#table-of-contents)

### Tech Stack [↑](#table-of-contents)

| Component | Technology |
|---|---|
| Chart library | d3-org-chart v3 (via CDN) |
| Dependency | d3 v7 (via CDN) |
| Wrapper | Blazor WASM component with IJSRuntime interop |
| Styling | MudBlazor v9 components (search bar, context menu, dialogs) + custom CSS for node cards |
| API | ASP.NET Core endpoint on existing API |
| Data | EF Core query with eager loading |

### Component Structure [↑](#table-of-contents)

```
Pages/Organogram/Organogram.razor           ← Page: hosts search bar + chart component
Components/PmsOrganogram.razor             ← Blazor wrapper for d3-org-chart
wwwroot/js/organogram-interop.js           ← JS interop: init, events, cleanup
wwwroot/index.html                         ← CDN script tags for d3 + d3-org-chart
Controllers/OrganogramController.cs        ← API endpoint
Application/Organogram/OrganogramNodeDto   ← DTO for flat node list
Application/Organogram/GetOrganogramQuery  ← Query with role-based filtering
```

### Data Flow [↑](#table-of-contents)

```
Blazor page loads
  → calls GET /api/v1/organogram (role-filtered server-side)
  → receives flat list of OrganogramNodeDto objects
  → passes JSON to JS via IJSRuntime
  → d3-org-chart builds tree from parentId relationships
  → renders SVG with custom HTML node templates

User clicks node
  → JS fires DotNetObjectReference callback
  → Blazor shows MudMenu context menu

HR Admin drags node onto another
  → JS fires onNodeDrop callback with sourceId + targetId
  → Blazor calls PUT /api/v1/employees/{id} to update ManagerId or DepartmentId
  → on success, JS updates chart data and re-renders
```

## Organogram Views [↑](#table-of-contents)

### Zoomed-Out View (Departments) [↑](#table-of-contents)

The default view when the organogram page loads. Shows the department hierarchy as a tree of department cards connected by parent→child lines.

- Each department rendered as a compact stats card (see [Department Card](#department-card))
- Department hierarchy derived from `Department.ParentDepartmentId`
- Click a department card to zoom in and expand to employee view
- Connecting lines show parent→child department relationships

### Zoomed-In View (Employees) [↑](#table-of-contents)

When the user zooms into a department (by clicking or zooming), the department card expands to show individual employees within it.

- Each employee rendered as a header banner card (see [Employee Card](#employee-card))
- Reporting lines drawn between employees based on `Employee.ManagerId`
- Department head nodes get a subtle badge/indicator to distinguish them
- Employees without direct reports shown as leaf nodes

### Zoom Transitions [↑](#table-of-contents)

- Smooth animated transition between zoom levels (d3-org-chart native)
- Clicking a department at zoom-out level zooms in and expands its employees
- Breadcrumb trail above the chart shows navigation path (e.g., "All → Engineering → Platform Team")
- Clicking a breadcrumb segment zooms back to that level

### Cross-Department Reporting Lines [↑](#table-of-contents)

When a manager is in a different department from their direct report (uncommon but possible), the reporting line is rendered as a dashed line to visually distinguish it from intra-department reporting lines.

## Node Card Designs [↑](#table-of-contents)

### Department Card [↑](#table-of-contents)

Compact stats card used in the zoomed-out view.

```
┌──────────────────────────────┐
│  Engineering                 │  ← Department name (bold)
│  Head: Sarah Chen            │  ← Department head name
│                              │
│  24 people    3 sub-depts    │  ← Headcount + child department count
└──────────────────────────────┘
```

- Border colour: module colour (#3b82f6 Foundation blue)
- Background: dark card (#1c2333)
- Headcount includes all employees in the department and its sub-departments

### Employee Card [↑](#table-of-contents)

Header banner card used in the zoomed-in view.

```
┌──────────────────────────────┐
│ ██ [JN] James Nkosi          │  ← Coloured header with initials avatar + name
├──────────────────────────────┤
│  Team Lead                   │  ← Title
│  4 direct reports            │  ← Direct reports count (if > 0)
└──────────────────────────────┘
```

- Header background: module colour (based on department)
- Initials avatar: circular, white text on semi-transparent white background
- Direct reports count only shown for employees who have reports
- Department head badge: small indicator icon on the header

## Access Control [↑](#table-of-contents)

### Role-Based Visibility [↑](#table-of-contents)

| Role | Visibility | Actions |
|---|---|---|
| Employee | Own department + sub-departments, with collapsed ancestor chain for context | Context menu: View Profile, View Goals |
| Manager | Full org chart | Context menu: View Profile, View Goals, View Team |
| DeptHead | Full org chart | Context menu: View Profile, View Goals, View Team |
| HRAdmin | Full org chart | Context menu + management actions, drag-and-drop |
| Executive | Full org chart | Context menu: View Profile, View Goals, View Team |

### Scoped View for Regular Employees [↑](#table-of-contents)

Regular employees (Role = Employee) see:
- Their own department and its sub-departments with full employee detail
- Ancestor departments up to the root shown as greyed-out/collapsed nodes for context
- Their own position highlighted

This scoping is enforced server-side by the API endpoint — the client only receives the nodes the user is authorised to see.

## Interactions [↑](#table-of-contents)

### Context Menu [↑](#table-of-contents)

Right-click (desktop) or long-press (mobile-web) on a node shows a MudMenu.

**On employee nodes (all users):**
- "View Profile" → navigates to `/employees/{id}`
- "View Goals" → navigates to `/goals?employeeId={id}`
- "View Team" → zooms into that person's direct reports subtree (via ManagerId chain)

**On department nodes (all users):**
- "View Department" → navigates to `/departments/{id}`
- "View Employees" → expands/zooms into that department's employees

**On employee nodes (HR Admin only):**
- "Reassign Manager" → opens a picker dialog to select new manager
- "Move to Department" → opens a department picker dialog

### Drag-and-Drop Management (HR Admin) [↑](#table-of-contents)

HR Admins can:
- **Drag an employee onto another employee** → reassigns `ManagerId` (the dragged employee now reports to the target)
- **Drag an employee onto a department** → moves `DepartmentId` (the employee is now in that department)

Both actions:
- Show a confirmation dialog before applying (with Sage override warning — see [Sage Field Ownership](#sage-field-ownership-and-drag-and-drop))
- Call `PUT /api/v1/employees/{id}` on the existing `EmployeesController` (the `OrganogramController` only serves the GET endpoint)
- Log to the audit trail (channel = "Web")
- Re-render the chart on success

Drag-and-drop is disabled for non-HR Admin roles.

### Search [↑](#table-of-contents)

- `MudAutocomplete<OrganogramNodeDto>` with search icon positioned above the organogram canvas
- Debounced input (300ms), searches client-side (all loaded data)
- Searches both employee names and department names
- Dropdown results:
  - Employee results: "Name — Title (Department)"
  - Department results: "Department Name (N employees)"
- Selecting a result calls d3-org-chart's `setCentered(nodeId)` to zoom/pan to the node with a highlight pulse animation

## Navigation Integration [↑](#table-of-contents)

### Sidebar Placement [↑](#table-of-contents)

The Organogram is added as the first item under the Organisation nav group:

```
Organisation (visible to Manager+)
├── Organogram         ← NEW: /organogram
├── Directory           (existing: /employees)
└── Departments         (existing: /departments)
```

Regular employees cannot see the Organisation group. Their access point is the "My Team" dashboard widget.

### My Team Dashboard Widget [↑](#table-of-contents)

A card on the existing Dashboard page, visible to all roles:

- Shows the logged-in user's direct manager and their peers/direct reports
- "View in Organogram" link opens the organogram zoomed to their position
- For regular employees, this is the primary entry point to their scoped organogram view

## API Design [↑](#table-of-contents)

### Organogram Endpoint [↑](#table-of-contents)

```
GET /api/v1/organogram
```

- Returns a flat list of `OrganogramNodeDto` objects
- d3-org-chart builds the tree client-side from `parentId` references
- Role-based filtering applied server-side:
  - **Employee**: returns nodes within the user's department and sub-departments, plus collapsed ancestor chain
  - **Manager+**: returns all nodes
- Single EF Core query with eager loading (Employee + Department) — no N+1

### Node Data Shape [↑](#table-of-contents)

```json
{
  "id": "guid",
  "parentId": "guid (ManagerId for employees, ParentDepartmentId for departments)",
  "name": "James Nkosi",
  "title": "Team Lead",
  "departmentId": "guid",
  "departmentName": "Engineering",
  "directReportsCount": 3,
  "isDepartmentHead": true,
  "nodeType": "employee | department",
  "employeeCount": null,
  "childDepartmentCount": null
}
```

- `nodeType: "department"` entries used for the zoomed-out view (include `employeeCount` and `childDepartmentCount`)
- `nodeType: "employee"` entries used for the zoomed-in view (include `title`, `directReportsCount`, `isDepartmentHead`)
- `parentId` links: for employees it's their `ManagerId`, for departments it's their `ParentDepartmentId`

## Technical Implementation [↑](#table-of-contents)

### Library Loading [↑](#table-of-contents)

Added to `wwwroot/index.html` via CDN — no npm or libman:

```html
<script src="https://cdn.jsdelivr.net/npm/d3@7"></script>
<script src="https://cdn.jsdelivr.net/npm/d3-org-chart@3"></script>
```

### JS Interop Layer [↑](#table-of-contents)

File: `wwwroot/js/organogram-interop.js`

Functions exposed to Blazor:

| Function | Purpose |
|---|---|
| `initOrgChart(containerId, data, options)` | Initialise chart with data and configuration |
| `updateData(data)` | Refresh chart after data changes (post drag-drop) |
| `setCentered(nodeId)` | Zoom/pan to a specific node (search result) |
| `expandNode(nodeId)` | Expand a collapsed node |
| `collapseNode(nodeId)` | Collapse an expanded node |
| `onNodeClick(callback)` | Register Blazor callback for node click events |
| `onNodeDrop(callback)` | Register Blazor callback for drag-drop events (HR Admin) |
| `destroy()` | Cleanup on component dispose |

### Blazor Wrapper Component [↑](#table-of-contents)

File: `Components/PmsOrganogram.razor`

| Parameter | Type | Purpose |
|---|---|---|
| `Data` | `List<OrganogramNodeDto>` | Flat node list passed to JS |
| `EnableDragDrop` | `bool` | Enabled for HR Admin only |
| `HighlightNodeId` | `Guid?` | Highlights a specific node (search result) |
| `OnNodeClicked` | `EventCallback<Guid>` | Fires when a node is clicked (parent handles context menu) |
| `OnNodeReassigned` | `EventCallback<(Guid EmployeeId, Guid NewParentId)>` | Fires on drag-drop (parent handles API call) |

- Implements `IAsyncDisposable` for JS cleanup
- Renders `<div id="org-chart-container">` that d3-org-chart takes over
- Uses `DotNetObjectReference` for JS→Blazor callbacks

## Audit & Security [↑](#table-of-contents)

- All management actions (reassign manager, move department) logged via existing audit trail with channel = "Web"
- Role-based API filtering prevents data leakage — regular employees never receive nodes outside their scope
- Drag-and-drop actions require confirmation dialog before API call
- API endpoint validates that the requesting user has HR Admin role before accepting write operations
- Standard CSRF and auth middleware applies (existing API security)

## States and Error Handling [↑](#table-of-contents)

| State | Behaviour |
|---|---|
| **Loading** | Skeleton placeholder with pulsing department-shaped outlines while API call completes |
| **Empty department** | Department card shown with "0 people" — zooming in shows an empty container with "No employees in this department" message |
| **API error** | MudAlert banner above the chart: "Could not load organisation data. Please try again." with retry button |
| **JS init failure** | Fallback message: "Organogram could not be loaded. Please refresh the page." (d3 CDN unreachable) |
| **No search results** | Autocomplete dropdown shows "No matching employees or departments" |
| **Drag-drop failure** | MudSnackbar error: "Could not reassign employee. Please try again." — chart reverts to previous state |
| **Scoped view (employee)** | Ancestor departments shown as greyed-out collapsed nodes with a subtle "Limited view" indicator |

## Design Decisions [↑](#table-of-contents)

### Graduating Department Hierarchy from Parking Lot [↑](#table-of-contents)

The main PMS design spec lists "Department Hierarchy Navigation" in the Roadmap Parking Lot as a deferred feature. Implementing the organogram graduates this item from the parking lot.

The `Department.ParentDepartmentId` field already exists in the entity model and is populated during Sage sync. The organogram provides the UI component that was missing — a visual tree for browsing the department hierarchy. The main spec's parking lot entry should be updated to reference this organogram spec as the implementation.

### Sage Field Ownership and Drag-and-Drop [↑](#table-of-contents)

The main PMS spec defines `Employee.ManagerId` and `Employee.DepartmentId` as Sage-owned (read-only in PMS). The organogram's drag-and-drop feature allows HR Admins to modify these fields, creating a conflict.

**Resolution:** PMS-initiated changes to `ManagerId` and `DepartmentId` are treated as **manual overrides** that persist until the next Sage sync. The confirmation dialog warns the HR Admin:

> "This change will take effect immediately but may be overwritten on the next Sage data sync. To make this change permanent, also update the employee's record in Sage."

This is consistent with how the system already handles PMS Bulk Edit — HR Admins can modify PMS-owned fields, and the override/sync boundary is clearly communicated. If a future Direct Sage API Integration is implemented (parking lot item), these overrides could be written back to Sage automatically.
