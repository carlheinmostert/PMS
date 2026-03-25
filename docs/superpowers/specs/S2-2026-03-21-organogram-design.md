# Organogram Feature -- Design Spec

## Version History
[^ toc](#table-of-contents)

| Version | Date | Summary |
|---------|------|---------|
| 1.0 | 2026-03-21 | Initial spec: combined view, semantic zoom, d3-org-chart integration, access control, context menu, search, drag-and-drop management |
| 2.0 | 2026-03-22 | Post-implementation update: replaced d3-org-chart with d3-flextree for unified dept/employee tree; removed popup context menu in favour of click-to-select with collapsible detail panel; added embedded in-place editing via EmployeeDetail/DepartmentDetail forms; added focus drill-down with accumulating breadcrumbs, expand-hierarchy, floating action icons, compact mode; updated node card designs (black dept cards, crown/people/tree icons); added Employee Directory grid enhancements (Excel-style filters, sorting, pagination, avatars, quick actions, CSV export); removed Departments from nav (Organogram + Directory only); added highlight navigation from directory |
| 2.1 | 2026-03-22 | Safari compatibility and UI refinements: foreignObject DOM mutation rule (never modify after initial render); SVG rect glow for selection instead of border overlay; three SVG hover action icons (magnifier, tree, chevron) replacing always-visible icons; hidden built-in expand/collapse button; double-click to toggle next level; d3 zoom transform for centering; ResizeObserver only updates SVG dimensions; node templates simplified (no position:absolute, no inline SVGs, text glyphs for badges) |
| 2.2 | 2026-03-23 | Document silent data refresh behaviour (expansion/zoom state preservation on panel close); add department head movement warning for cross-department reassignment |
| 2.3 | 2026-03-23 | Resizable detail panel with draggable splitter (6px, 400-800px, localStorage). Pin toggle (pushpin icon, pinned=stays open, unpinned=auto-retracts, state in localStorage). Employee Organisation sentence flow with inline Click-to-Edit. Progressive next-level expansion (chevron expands one level deeper each click). Tooltip renames for expand actions. Sage tooltip convention (amber info icon instead of text labels). |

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
  - [Silent Data Refresh](#silent-data-refresh)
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
  - [Node Selection and Detail Panel](#node-selection-and-detail-panel)
  - [Resizable Detail Panel](#resizable-detail-panel)
  - [Pin Toggle](#pin-toggle)
  - [Employee Organisation Section](#employee-organisation-section)
  - [Focus Drill-Down](#focus-drill-down)
  - [Expand Hierarchy](#expand-hierarchy)
  - [Progressive Next-Level Expansion](#progressive-next-level-expansion)
  - [Floating Action Icons](#floating-action-icons)
  - [Drag-and-Drop Management (HR Admin)](#drag-and-drop-management-hr-admin)
  - [Search](#search)
  - [Department Head Movement Warning](#department-head-movement-warning)
- [Navigation Integration](#navigation-integration)
  - [Sidebar Placement](#sidebar-placement)
  - [My Team Dashboard Widget](#my-team-dashboard-widget)
- [Employee Directory Enhancements](#employee-directory-enhancements)
  - [Excel-Style Column Filters](#excel-style-column-filters)
  - [Grid Features](#grid-features)
  - [Quick Actions](#quick-actions)
  - [Standard Grid Pattern](#standard-grid-pattern)
- [API Design](#api-design)
  - [Organogram Endpoint](#organogram-endpoint)
  - [Node Data Shape](#node-data-shape)
- [Technical Implementation](#technical-implementation)
  - [Library Loading](#library-loading)
  - [JS Interop Layer](#js-interop-layer)
  - [Blazor Wrapper Component](#blazor-wrapper-component)
  - [Safari Compatibility Rules](#safari-compatibility-rules)
  - [Selection and Centering](#selection-and-centering)
- [Audit & Security](#audit-security)
- [States and Error Handling](#states-and-error-handling)
- [Design Decisions](#design-decisions)
  - [Graduating Department Hierarchy from Parking Lot](#graduating-department-hierarchy-from-parking-lot)
  - [Sage Field Ownership and Drag-and-Drop](#sage-field-ownership-and-drag-and-drop)

## Overview
[^ toc](#table-of-contents)

An interactive organogram (organisation chart) for the PMS, visualising the department hierarchy and employee reporting structure in a single combined view. Uses semantic zoom to handle a workforce of 500-1000+ employees: departments shown at the overview level, with drill-down into individual employees and their manager->subordinate reporting chains.

Built with d3-flextree (via JavaScript interop) inside a Blazor WASM wrapper component. The organogram renders on a white background with dark connection lines (#4b5563, 2px) and uses compact mode for narrower subtrees. It is a working tool -- not just a viewer -- with click-to-select detail panel navigation for all users, focus drill-down, and drag-and-drop reassignment for HR Admins.

## Goals
[^ toc](#table-of-contents)

- Visualise the full department hierarchy and employee reporting tree in one view
- Make the reporting structure (who reviews whom) immediately clear
- Handle 500-1000+ employees with smooth performance
- Provide quick navigation to employee profiles, goals, and teams
- Enable HR Admins to reassign managers and move employees between departments directly on the chart

## Non-Goals
[^ toc](#table-of-contents)

- Export to PDF/PNG (may be added later)
- Historical org chart snapshots (not tracking how the org looked at a past date)
- WhatsApp channel access to the organogram (web only)
- Editing department structure (departments are synced from Sage)

## Reporting Structure Explained
[^ toc](#table-of-contents)

### ManagerId vs HeadId
[^ toc](#table-of-contents)

The PMS data model has two relationships that are often confused. Understanding the distinction is essential for how the organogram works and how performance reviews are assigned.

| Relationship | Purpose | Drives |
|---|---|---|
| `Employee.ManagerId` -> `Employee` | Who manages this person's **performance** | Organogram hierarchy, review assignments, "View Team" |
| `Department.HeadId` -> `Employee` | Who **leads** this department (structural/admin role) | Department card display, admin purposes |

`ManagerId` is the single foreign key that creates the reporting tree. It determines:
- Who appears as someone's manager on the organogram
- Who is assigned to review this person's performance
- Who sees this person in their "View Team" scope

`HeadId` is a structural designation on the department. The department head is typically also the manager of the team leads within that department, but the two concepts are independent in the data model.

### Multi-Level Hierarchy Within a Department
[^ toc](#table-of-contents)

A single department can contain multiple levels of reporting hierarchy via `ManagerId`. This is common in larger departments:

```
Engineering Department (HeadId -> Sarah Chen)
|
+-- Sarah Chen (Dept Head, Role: DeptHead)
    +-- James Nkosi (Team Lead, Role: Manager)
    |   +-- Sipho Dlamini (Developer, Role: Employee)      <- ManagerId -> James
    |   +-- Lindiwe Khumalo (Developer, Role: Employee)    <- ManagerId -> James
    |   +-- Bongani Zulu (Developer, Role: Employee)       <- ManagerId -> James
    |
    +-- Thandi Moyo (Team Lead, Role: Manager)
        +-- Pieter van Wyk (QA, Role: Employee)            <- ManagerId -> Thandi
        +-- Naledi Molefe (QA, Role: Employee)             <- ManagerId -> Thandi
```

**Performance management flow:** Sarah reviews James and Thandi. James reviews Sipho, Lindiwe, and Bongani. Thandi reviews Pieter and Naledi. The `ManagerId` chain is the review chain.

This means the organogram's "View Team" feature, when clicked on James, shows James -> Sipho, Lindiwe, Bongani. It follows the `ManagerId` tree, not department membership.

## Architecture
[^ toc](#table-of-contents)

### Tech Stack
[^ toc](#table-of-contents)

| Component | Technology |
|---|---|
| Chart library | d3-flextree (via CDN) -- replaced d3-org-chart during implementation |
| Dependency | d3 v7 (via CDN) |
| Wrapper | Blazor WASM component with IJSRuntime interop |
| Styling | MudBlazor v9 components (search bar, context menu, dialogs) + custom CSS for node cards |
| API | ASP.NET Core endpoint on existing API |
| Data | EF Core query with eager loading |

### Component Structure
[^ toc](#table-of-contents)

```
Pages/Organogram/Organogram.razor           <- Page: hosts search bar + chart component
Components/PmsOrganogram.razor             <- Blazor wrapper for d3-org-chart
wwwroot/js/organogram-interop.js           <- JS interop: init, events, cleanup
wwwroot/index.html                         <- CDN script tags for d3 + d3-org-chart
Controllers/OrganogramController.cs        <- API endpoint
Application/Organogram/OrganogramNodeDto   <- DTO for flat node list
Application/Organogram/GetOrganogramQuery  <- Query with role-based filtering
```

### Data Flow
[^ toc](#table-of-contents)

```
Blazor page loads
  -> calls GET /api/v1/organogram (role-filtered server-side)
  -> receives flat list of OrganogramNodeDto objects
  -> passes JSON to JS via IJSRuntime
  -> d3-org-chart builds tree from parentId relationships
  -> renders SVG with custom HTML node templates

User clicks node
  -> JS fires DotNetObjectReference callback
  -> Blazor selects node, opens collapsible detail panel with embedded entity form

HR Admin drags node onto another
  -> JS fires onNodeDrop callback with sourceId + targetId
  -> Blazor calls PUT /api/v1/employees/{id} to update ManagerId or DepartmentId
  -> on success, JS updates chart data and re-renders
```

### Silent Data Refresh
[^ toc](#table-of-contents)

When the detail panel is closed (after a potential edit), the organogram refreshes its data silently -- no loading spinner, no chart destruction. Data is updated in-place via the JS `updateData()` method.

The `updateData()` method performs these steps:

1. Captures current expansion state (which nodes are expanded/collapsed) by reading `_expanded` flags from allNodes
2. Captures current zoom/pan transform
3. Runs tree unification on the new data (department head re-parenting, cross-department fixes, virtual root)
4. Sets `_expanded` flags on new data objects matching previously expanded nodes
5. Calls `chart.data(data).render()` which preserves expansion state
6. Restores zoom/pan transform
7. Re-adds SVG action icons

Additional details:

- A cache-busting query parameter (`?_=timestamp`) is appended to the API call to ensure fresh data from the server
- Focus path (breadcrumbs) are preserved in Blazor state and re-applied after refresh
- The same silent refresh applies when navigating to `/organogram` from other pages

**Why this matters:** Users can edit entities in the detail panel and see changes reflected immediately in the organogram without losing their drill-down state, expanded nodes, or zoom position. The previous approach (full reload) destroyed the chart and reset to the default 2-level expansion.

## Organogram Views
[^ toc](#table-of-contents)

### Zoomed-Out View (Departments)
[^ toc](#table-of-contents)

The default view when the organogram page loads. Shows the department hierarchy as a tree of department cards connected by parent->child lines.

- Each department rendered as a compact stats card (see [Department Card](#department-card))
- Department hierarchy derived from `Department.ParentDepartmentId`
- Click a department card to zoom in and expand to employee view
- Connecting lines show parent->child department relationships

### Zoomed-In View (Employees)
[^ toc](#table-of-contents)

When the user zooms into a department (by clicking or zooming), the department card expands to show individual employees within it.

- Each employee rendered as a header banner card (see [Employee Card](#employee-card))
- Reporting lines drawn between employees based on `Employee.ManagerId`
- Department head nodes get a subtle badge/indicator to distinguish them
- Employees without direct reports shown as leaf nodes

### Zoom Transitions
[^ toc](#table-of-contents)

- Smooth animated transition between zoom levels (d3-org-chart native)
- Clicking a department at zoom-out level zooms in and expands its employees
- Breadcrumb trail above the chart shows navigation path (e.g., "All -> Engineering -> Platform Team")
- Clicking a breadcrumb segment zooms back to that level

### Cross-Department Reporting Lines
[^ toc](#table-of-contents)

When a manager is in a different department from their direct report (uncommon but possible), the reporting line is rendered as a dashed line to visually distinguish it from intra-department reporting lines.

## Node Card Designs
[^ toc](#table-of-contents)

### Department Card
[^ toc](#table-of-contents)

Compact card for department nodes in the unified tree.

```
+------------------------------+
| [AccountTree]                |  <- AccountTree icon
|  Engineering                 |  <- Department name (bold, white)
|  Head: Sarah Chen            |  <- Subtitle (gray text)
|                              |
|  24 people    3 sub-depts    |  <- Headcount + child department count
+------------------------------+
  [magnifier] [tree] [chevron]    <- SVG hover icons (above card, hidden by default)
```

- Background: black (#000000)
- Border: gray (#7a7a7a)
- Subtitle text: white
- Icon: text glyph for AccountTree (no inline SVGs -- Safari foreignObject constraint)
- Dept head badge uses text glyph, not inline SVG
- No position:absolute or overflow:visible in node templates (breaks Safari foreignObject)
- SVG hover action icons positioned above the card (hidden by default, appear on hover):
  - Magnifier (drill-down/focus): filters tree to this department's subtree
  - Tree (expand hierarchy): recursively expands all children + auto-fits
  - Chevron (toggle next level): expand/collapse one level of children

### Employee Card
[^ toc](#table-of-contents)

Header banner card for employee nodes in the unified tree.

```
+------------------------------+
| [Crown/People] James Nkosi  |  <- Blue header with icon + name
+------------------------------+
|  Team Lead                   |  <- Title (white body text)
|  4 direct reports            |  <- Direct reports count (if > 0)
+------------------------------+
  [magnifier] [tree] [chevron]    <- SVG hover icons (above card, hidden by default)
```

- Background: dark (#1c2333)
- Header background: blue (#3b82f6)
- Body text: white
- Icon: text glyph for Crown (department heads) or People (regular employees) -- no inline SVGs
- Direct reports count only shown for employees who have reports
- No position:absolute or overflow:visible in node templates (breaks Safari foreignObject)
- SVG hover action icons identical to department cards (magnifier, tree, chevron -- appear on hover)

## Access Control
[^ toc](#table-of-contents)

### Role-Based Visibility
[^ toc](#table-of-contents)

| Role | Visibility | Actions |
|---|---|---|
| Employee | Own department + sub-departments, with collapsed ancestor chain for context | Context menu: View Profile, View Goals |
| Manager | Full org chart | Context menu: View Profile, View Goals, View Team |
| DeptHead | Full org chart | Context menu: View Profile, View Goals, View Team |
| HRAdmin | Full org chart | Context menu + management actions, drag-and-drop |
| Executive | Full org chart | Context menu: View Profile, View Goals, View Team |

### Scoped View for Regular Employees
[^ toc](#table-of-contents)

Regular employees (Role = Employee) see:
- Their own department and its sub-departments with full employee detail
- Ancestor departments up to the root shown as greyed-out/collapsed nodes for context
- Their own position highlighted

This scoping is enforced server-side by the API endpoint -- the client only receives the nodes the user is authorised to see.

## Interactions
[^ toc](#table-of-contents)

### Node Selection and Detail Panel
[^ toc](#table-of-contents)

Click on any node to select it. Selection behaviour:

- Clicked node receives an amber background glow (SVG rect behind the card, not border overlay on top) -- uses `insertBefore` first child so the glow renders behind the foreignObject
- Selection and clear use `_updateSelectionClass()` which only modifies SVG elements, never foreignObject (Safari compatibility)
- `setActiveNodeCentered(false)` prevents d3-org-chart internal re-render on click
- A collapsible right detail panel opens automatically
- The detail panel embeds the actual EmployeeDetail or DepartmentDetail form component (using `Embedded=true` parameter) with full in-place editing
- Panel auto-opens on select, collapses on deselect or close button click
- A `ResizeObserver` only updates SVG width/height attributes -- it never calls render() (Safari compatibility)
- Panel width is responsive: min(480px, 45vw)

There is no popup context menu -- all navigation and actions are handled through the detail panel and floating action icons.

**Double-click:** Double-clicking a card toggles the next level (expand/collapse one level of children). This is a shortcut equivalent to the chevron hover icon.

### Resizable Detail Panel
[^ toc](#table-of-contents)

The detail panel supports drag-to-resize via a draggable splitter handle:

- **Splitter handle:** 6px wide vertical bar on the left edge of the panel, with a subtle grab cursor
- **Drag range:** 400px (minimum) to 800px (maximum)
- **Stored in localStorage:** Panel width persisted as `pms-organogram-panel-width` so the user's preference survives page reloads
- **Default width:** 480px (or min(480px, 45vw) on smaller viewports)
- **Interaction:** Click and drag the splitter handle horizontally. The chart area resizes in real-time via the existing ResizeObserver

### Pin Toggle
[^ toc](#table-of-contents)

A pushpin icon in the detail panel header controls whether the panel stays open when clicking elsewhere on the chart:

- **Pinned (pushpin upright):** Panel stays open when clicking other nodes on the chart. Clicking a new node updates the panel content without closing it first. Panel stays open when clicking the chart background.
- **Unpinned (pushpin tilted):** Panel auto-retracts when clicking the chart background (deselects node). Clicking a different node closes the current panel and opens it for the new node.
- **State persisted in localStorage** as `pms-organogram-panel-pinned` (boolean)
- **Default:** Unpinned

### Employee Organisation Section
[^ toc](#table-of-contents)

The detail panel for employees shows an Organisation section with a sentence flow layout instead of separate labelled fields:

**Sentence flow format:**

> **Title** (job title) **in** Department (department name) **reports to** Manager (manager name)

Example: **Team Lead** in **Engineering** reports to **Sarah Chen**

- Each value is rendered as a Click-to-Edit field (see [CRUD Entity Form Standard -- Pattern 5](S3-2026-03-22-crud-entity-form-standard.md#pattern-5-click-to-edit-inline-field-editor))
- Title, Department, and Manager are Sage-synced: show amber info icon (i) with tooltip "Synced from Sage. Changes may be overwritten on next sync." instead of "Synced from Sage" text labels
- Department and Manager values are clickable links in view mode (navigate to the entity)
- In edit mode (HR Admin), clicking a value transforms it into an inline EntitySelector for FK fields or MudTextField for scalar fields
- Non-HR-Admin users see read-only text with Sage tooltip icons

**Sage tooltip convention (all entity forms):**
- Replaces "Synced from Sage" text labels with a small amber info icon (i)
- Tooltip on hover: "Synced from Sage. Changes may be overwritten on next sync."
- Less visual clutter while preserving the ownership signal

### Focus Drill-Down
[^ toc](#table-of-contents)

The focus (magnifier) floating icon on each node filters the tree to show only that node's subtree:

- Clicking focus on a department shows only that department and its descendants
- Clicking focus on an employee shows only that employee and their direct reports chain
- Breadcrumbs accumulate as you drill deeper (e.g., "All -> Engineering -> Platform Team -> James Nkosi")
- Clicking any breadcrumb segment navigates back to that level
- "All" breadcrumb resets to the full tree view

### Expand Hierarchy
[^ toc](#table-of-contents)

The expand (tree) floating icon recursively expands the hierarchy from the clicked node:

- All collapsed children, grandchildren, etc. are expanded in one action
- Useful for exploring a full department subtree without clicking each node individually
- **Tooltip:** "Expand Full Hierarchy"

### Progressive Next-Level Expansion
[^ toc](#table-of-contents)

The chevron floating icon progressively expands one level deeper each click:

- First click: expands the immediate children of the clicked node
- Second click: expands grandchildren (one level deeper)
- Each subsequent click expands one more level
- If all levels are already expanded, the next click collapses back to just the node's immediate children
- **Tooltip:** "Expand Next Level"

### Floating Action Icons
[^ toc](#table-of-contents)

Each node card has three SVG hover action icons positioned above the card (hidden by default, appear on mouse hover):

- **Magnifier icon** -- focus/drill-down into this node's subtree (tooltip: "Focus on Subtree")
- **Tree icon** -- recursively expand full hierarchy from this node + auto-fit the view (tooltip: "Expand Full Hierarchy")
- **Chevron icon** -- progressively expand one level deeper each click (tooltip: "Expand Next Level")

Icons are pure SVG elements appended to the node `g` elements (not inside foreignObject). An invisible hit area rect above each card extends the hover zone to the icons. Icons use dark colours (#374151) against the white chart background. The built-in d3-org-chart expand/collapse button is hidden (`nodeButtonWidth(0).nodeButtonHeight(0)`) because it caused spatial overlap issues.

These icons do not require a right-click or context menu.

### Drag-and-Drop Management (HR Admin)
[^ toc](#table-of-contents)

HR Admins can:
- **Drag an employee onto another employee** -> reassigns `ManagerId` (the dragged employee now reports to the target)
- **Drag an employee onto a department** -> moves `DepartmentId` (the employee is now in that department)

Both actions:
- Show a confirmation dialog before applying (with Sage override warning -- see [Sage Field Ownership](#sage-field-ownership-and-drag-and-drop))
- Call `PUT /api/v1/employees/{id}` on the existing `EmployeesController` (the `OrganogramController` only serves the GET endpoint)
- Log to the audit trail (channel = "Web")
- Re-render the chart on success

Drag-and-drop is disabled for non-HR Admin roles.

### Search
[^ toc](#table-of-contents)

- `MudAutocomplete<OrganogramNodeDto>` with search icon positioned above the organogram canvas
- Debounced input (300ms), searches client-side (all loaded data)
- Searches both employee names and department names
- Dropdown results:
  - Employee results: "Name -- Title (Department)"
  - Department results: "Department Name (N employees)"
- Selecting a result zooms/pans to the node with a highlight pulse animation
- **Navigate from Employee Directory:** Clicking "View in Organogram" from the Employee Directory navigates to `/organogram?highlight={id}` which auto-selects the employee, expands ancestors, and centers the view on their node

### Department Head Movement Warning
[^ toc](#table-of-contents)

When an HR Admin changes an employee's department and that employee is the head of their current department, a confirmation dialog warns:

> "This employee is currently the head of {Department}. Moving them will leave it without a head."

The same warning appears when unlinking a department head from their department via the LinkableCollection component. The user can cancel or proceed.

## Navigation Integration
[^ toc](#table-of-contents)

### Sidebar Placement
[^ toc](#table-of-contents)

The Organogram and Employee Directory are the two items under the Organisation nav group. Departments was removed as a separate nav entry -- department browsing is handled through the Organogram and the detail panel.

```
Organisation (visible to Manager+)
+-- Organogram         /organogram
+-- Directory          /employees
```

Regular employees cannot see the Organisation group. Their access point is the "My Team" dashboard widget.

### My Team Dashboard Widget
[^ toc](#table-of-contents)

A card on the existing Dashboard page, visible to all roles:

- Shows the logged-in user's direct manager and their peers/direct reports
- "View in Organogram" link opens the organogram zoomed to their position
- For regular employees, this is the primary entry point to their scoped organogram view

## Employee Directory Enhancements
[^ toc](#table-of-contents)

The Employee Directory (`/employees`) was significantly enhanced alongside the Organogram to serve as the primary tabular view of the workforce. These enhancements establish the standard grid pattern for all future entity list pages in the PMS.

### Excel-Style Column Filters
[^ toc](#table-of-contents)

Inline column header filters on key columns, providing Excel-like filtering without leaving the page:

- **Department** -- dropdown filter listing all departments
- **Role** -- dropdown filter for role flags (Employee, Manager, DeptHead, HRAdmin, Executive)
- **Channel** -- dropdown filter for preferred channel (Web, WhatsApp)
- **Status** -- dropdown filter defaulting to Active (Active, Inactive)

Filters are combinable -- selecting Department: Engineering + Role: Manager shows only engineering managers.

### Grid Features
[^ toc](#table-of-contents)

- **Sortable columns** -- click any column header to sort ascending/descending
- **Pagination** -- 25 rows per page by default, with options for 10/25/50/100
- **Avatar initials column** -- circular avatar with consistent colour derived from the employee name
- **Manager column** -- shows the reporting line (manager's name)
- **Channel indicator** -- Web or WhatsApp icon showing the employee's preferred channel
- **Search** -- text search across name, email, title, department, and role
- **Dense/comfortable toggle** -- switch between compact and spacious row heights
- **CSV export** -- export the current filtered result set as a CSV file

### Quick Actions
[^ toc](#table-of-contents)

Each row has a quick actions menu with:
- **View Profile** -- navigates to `/employees/{id}`
- **View Goals** -- navigates to `/goals?employeeId={id}`
- **View in Organogram** -- navigates to `/organogram?highlight={id}`, which auto-selects the employee, expands their ancestors, and centers the chart on their node

### Standard Grid Pattern
[^ toc](#table-of-contents)

This Employee Directory implementation is the reference pattern for all future entity list pages. New list pages (e.g., Goals list, Reviews list) should follow the same conventions: Excel-style column filters, sortable headers, pagination, quick actions, dense toggle, and CSV export.

## API Design
[^ toc](#table-of-contents)

### Organogram Endpoint
[^ toc](#table-of-contents)

```
GET /api/v1/organogram
```

- Returns a flat list of `OrganogramNodeDto` objects
- d3-org-chart builds the tree client-side from `parentId` references
- Role-based filtering applied server-side:
  - **Employee**: returns nodes within the user's department and sub-departments, plus collapsed ancestor chain
  - **Manager+**: returns all nodes
- Single EF Core query with eager loading (Employee + Department) -- no N+1

### Node Data Shape
[^ toc](#table-of-contents)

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

## Technical Implementation
[^ toc](#table-of-contents)

### Library Loading
[^ toc](#table-of-contents)

Added to `wwwroot/index.html` via CDN -- no npm or libman:

```html
<script src="https://cdn.jsdelivr.net/npm/d3@7"></script>
<script src="https://cdn.jsdelivr.net/npm/d3-org-chart@3"></script>
```

### JS Interop Layer
[^ toc](#table-of-contents)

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

### Blazor Wrapper Component
[^ toc](#table-of-contents)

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
- Uses `DotNetObjectReference` for JS->Blazor callbacks

### Safari Compatibility Rules
[^ toc](#table-of-contents)

Safari's WebKit engine breaks when ANY DOM changes are made to `foreignObject` elements after initial render. This is the single most important constraint for the organogram implementation. All interactive features must work around this rule:

1. **NEVER modify foreignObject DOM after initial render.** No adding/removing classes, no changing styles, no inserting child elements. Any mutation causes positioning bugs (cards jump to 0,0, stack on top of each other, or disappear).
2. **Selection highlight uses SVG rect glow BEHIND the card** (`insertBefore` first child of the node `g` element), not a border overlay or class change on the foreignObject.
3. **Selection/clear uses `_updateSelectionClass()`** which only modifies SVG elements (the glow rect), never touches foreignObject.
4. **`setActiveNodeCentered(false)`** prevents d3-org-chart from internally re-rendering on click (which would recreate foreignObject elements).
5. **`duration(0)` wrapper on render** for Safari to avoid animation-related foreignObject bugs.
6. **ResizeObserver only updates SVG width/height** attributes -- it never calls `render()`.
7. **Node templates use simple HTML only** -- no `position:absolute`, no `overflow:visible`, no inline SVGs. All of these break Safari foreignObject rendering.
8. **Action icons are pure SVG elements** appended to node `g` elements, outside foreignObject.

### Selection and Centering
[^ toc](#table-of-contents)

- Selection indicator: amber SVG rect with glow filter, rendered behind the card (`pointer-events:none`)
- Centering uses d3 zoom transform with `centerG` offset calculation, not `setCentered().render()` (which triggers a full re-render)
- `duration(0)` on initial render to avoid Safari foreignObject animation bugs

## Audit & Security
[^ toc](#table-of-contents)

- All management actions (reassign manager, move department) logged via existing audit trail with channel = "Web"
- Role-based API filtering prevents data leakage -- regular employees never receive nodes outside their scope
- Drag-and-drop actions require confirmation dialog before API call
- API endpoint validates that the requesting user has HR Admin role before accepting write operations
- Standard CSRF and auth middleware applies (existing API security)

## States and Error Handling
[^ toc](#table-of-contents)

| State | Behaviour |
|---|---|
| **Loading** | Skeleton placeholder with pulsing department-shaped outlines while API call completes |
| **Empty department** | Department card shown with "0 people" -- zooming in shows an empty container with "No employees in this department" message |
| **API error** | MudAlert banner above the chart: "Could not load organisation data. Please try again." with retry button |
| **JS init failure** | Fallback message: "Organogram could not be loaded. Please refresh the page." (d3 CDN unreachable) |
| **No search results** | Autocomplete dropdown shows "No matching employees or departments" |
| **Drag-drop failure** | MudSnackbar error: "Could not reassign employee. Please try again." -- chart reverts to previous state |
| **Scoped view (employee)** | Ancestor departments shown as greyed-out collapsed nodes with a subtle "Limited view" indicator |

## Design Decisions
[^ toc](#table-of-contents)

### Graduating Department Hierarchy from Parking Lot
[^ toc](#table-of-contents)

The main PMS design spec lists "Department Hierarchy Navigation" in the Roadmap Parking Lot as a deferred feature. Implementing the organogram graduates this item from the parking lot.

The `Department.ParentDepartmentId` field already exists in the entity model and is populated during Sage sync. The organogram provides the UI component that was missing -- a visual tree for browsing the department hierarchy. The main spec's parking lot entry should be updated to reference this organogram spec as the implementation.

### Sage Field Ownership and Drag-and-Drop
[^ toc](#table-of-contents)

The main PMS spec defines `Employee.ManagerId` and `Employee.DepartmentId` as Sage-owned (read-only in PMS). The organogram's drag-and-drop feature allows HR Admins to modify these fields, creating a conflict.

**Resolution:** PMS-initiated changes to `ManagerId` and `DepartmentId` are treated as **manual overrides** that persist until the next Sage sync. The confirmation dialog warns the HR Admin:

> "This change will take effect immediately but may be overwritten on the next Sage data sync. To make this change permanent, also update the employee's record in Sage."

This is consistent with how the system already handles PMS Bulk Edit -- HR Admins can modify PMS-owned fields, and the override/sync boundary is clearly communicated. If a future Direct Sage API Integration is implemented (parking lot item), these overrides could be written back to Sage automatically.
