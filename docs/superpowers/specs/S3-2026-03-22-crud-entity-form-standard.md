# CRUD Entity Form Standard -- Design Spec

## Version History
[^ toc](#table-of-contents)

| Version | Date | Summary |
|---------|------|---------|
| 1.0 | 2026-03-22 | Initial spec: three relationship editing patterns (EntitySelector, InlineChildEditor, RelatedCollection), Sage override UX, form styling standard, per-entity application matrix |
| 1.1 | 2026-03-22 | Renamed from "Relationship Editing & Form Standards" to "CRUD Entity Form Standard" to reflect broader scope as the central reference for all entity form conventions |
| 1.2 | 2026-03-23 | Added Pattern 4: LinkableCollection for editable inverse collections (search-to-link, X-to-unlink). Updated Employee, Department, Goal entity tables. |
| 1.3 | 2026-03-23 | Added Pattern 5: Click-to-Edit (Inline Field Editor) for editing scalar fields in place without switching to a separate edit layout. Five states (view, edit resting, active editing, dirty, saved), Tab rotation, batch save, Sage tooltip convention. Updated overview to five reusable components. |
| 1.4 | 2026-03-25 | Added WhatsApp Access sub-section to [Employee Form](#employee-form) specification -- PIN Status chip, Failed PIN Attempts, Account Locked status, Reset PIN and Unlock action buttons. HR Admin only. |

## Table of Contents

- [Version History](#version-history)
- [Overview](#overview)
- [Goals](#goals)
- [Non-Goals](#non-goals)
- [Relationship Editing Patterns](#relationship-editing-patterns)
  - [Pattern 1: EntitySelector (Zero-to-One)](#pattern-1-entityselector-zero-to-one)
  - [Pattern 2: InlineChildEditor (One-to-Many Owned)](#pattern-2-inlinechildeditor-one-to-many-owned)
  - [Pattern 3: RelatedCollection (Read-Only Inverse)](#pattern-3-relatedcollection-read-only-inverse)
  - [Pattern 4: LinkableCollection (Editable Inverse Collection)](#pattern-4-linkablecollection-editable-inverse-collection)
  - [Pattern 5: Click-to-Edit (Inline Field Editor)](#pattern-5-click-to-edit-inline-field-editor)
- [Sage Override UX](#sage-override-ux)
- [Application to Entities](#application-to-entities)
  - [Employee Form](#employee-form)
  - [Department Form](#department-form)
  - [Goal Form](#goal-form)
- [Form Styling Standard](#form-styling-standard)
  - [Layout Rules](#layout-rules)
  - [Field Styling](#field-styling)
  - [Spacing Rules](#spacing-rules)
  - [CSS Approach](#css-approach)
- [Component File Structure](#component-file-structure)
- [Key Changes from Current State](#key-changes-from-current-state)

## Overview
[^ toc](#table-of-contents)

Central reference for all standards governing entity create/read/update/delete forms in PMS. Covers relationship editing patterns, form styling conventions, layout rules, and any future form-related standards. Five reusable Blazor components handle all relationship types and inline field editing. A form styling standard ensures visual consistency.

Currently, each entity page implements its own ad-hoc approach to relationship editing -- some use MudSelect dropdowns, some use bespoke inline forms, and some hide relationships entirely. Form layouts vary in spacing, label style, and density. This spec establishes a single set of patterns that all entity pages must follow, starting with the three Phase 1 entities (Employee, Department, Goal) and extending to all future phases.

## Goals
[^ toc](#table-of-contents)

- Consistent UX for editing zero-to-one and one-to-many relationships across all entity forms
- Reusable components to reduce code duplication across future phases (Reviews, Feedback, PIPs, Competencies)
- Clean, compact form styling that replaces current inconsistent MudBlazor-heavy layouts
- Respect Sage data ownership with a clear HR Admin override pattern
- Every relationship in the data model is visible and navigable -- nothing hidden from the user

## Non-Goals
[^ toc](#table-of-contents)

- Drag-and-drop reordering of child collections (future enhancement)
- Bulk editing of relationships across multiple entities
- Inline creation of related entities (e.g., creating a new employee from within the goal form) -- always navigate to the entity's own page
- Mobile-specific responsive layouts (WhatsApp users do not use the web forms)

## Relationship Editing Patterns
[^ toc](#table-of-contents)

Five patterns cover every entity relationship and field editing need in the PMS data model. Patterns 1-4 handle relationships; Pattern 5 handles inline scalar field editing.

### Pattern 1: EntitySelector (Zero-to-One)
[^ toc](#table-of-contents)

**Purpose:** For fields where the current entity holds the foreign key. The user selects one related entity or clears the selection.

**Examples:** Employee.ManagerId, Employee.DepartmentId, Department.HeadId, Goal.EmployeeId, Goal.ParentGoalId

**View mode:**
- Displays a clickable link to the related entity (navigates to that entity's detail page)
- If null, displays "--" or "Not assigned"

**Edit mode:**
- MudAutocomplete with debounced server-side search (300ms)
- Dropdown shows rich preview items: name + title + department for employees, name + head for departments, title + status for goals
- On selection, a compact preview card appears below the field showing key details of the selected entity
- Clear button (X) to remove the selection
- Minimum 2 characters to trigger search

**Sage-owned fields (non-HR-Admin):**
- Read-only text with "Synced from Sage" label
- No selector rendered

**Sage-owned fields (HR Admin):**
- Full EntitySelector with amber warning banner (see [Sage Override UX](#sage-override-ux))

**Component parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| TItem | type param | The entity type being selected |
| Value | Guid? | Current selected entity ID (two-way bindable) |
| ValueChanged | EventCallback | Fires when selection changes |
| SearchFunc | Func | Async search function returning matching entities |
| DisplayFunc | Func | Returns display string for the selected value |
| PreviewTemplate | RenderFragment | Template for the dropdown item and preview card |
| Label | string | Field label text |
| ReadOnly | bool | Disables editing (view mode only) |
| ShowOverrideWarning | bool | Shows the Sage override amber warning |
| NavigateUrl | Func | Returns the URL to navigate to for the selected entity |

### Pattern 2: InlineChildEditor (One-to-Many Owned)
[^ toc](#table-of-contents)

**Purpose:** For child collections owned by the parent entity, where the child's foreign key points to the parent. The parent form manages the full lifecycle of these children.

**Examples:** Goal.KeyResults

**View mode:**
- Read-only table showing key columns for each child row
- No add/delete controls

**Edit mode:**
- Editable table with inline cells -- each cell renders the appropriate input type
- "Add" button below the table to append a new row with default values
- Delete button (trash icon) on each row
- New rows are added to the parent's collection and saved with the parent

**Supported column types:**

| Type | Rendered As |
|------|------------|
| Text | MudTextField inline |
| Number | MudNumericField inline |
| Decimal | MudNumericField with format string |
| Select | MudSelect with enum/option values |
| Boolean | MudCheckBox inline |

**Component parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| TItem | type param | The child entity type |
| Items | List | The child collection (two-way bindable) |
| Columns | List | Column definitions specifying field, header, type, width |
| OnAdd | Func | Factory function to create a new default child |
| OnDelete | EventCallback | Fires when a row is deleted |
| ReadOnly | bool | Disables editing (view mode only) |
| AddLabel | string | Text for the add button (e.g., "Add Key Result") |

**Column definition:**

| Property | Type | Description |
|----------|------|-------------|
| Field | Expression | Lambda selecting the property |
| Header | string | Column header text |
| ColumnType | enum | Text, Number, Decimal, Select, Boolean |
| Width | string | CSS width (e.g., "200px", "1fr") |
| Options | List | For Select type: list of options |
| Format | string | For Number/Decimal: format string |

### Pattern 3: RelatedCollection (Read-Only Inverse)
[^ toc](#table-of-contents)

**Purpose:** For collections where the foreign key lives on the OTHER entity. These are always read-only from the current entity's perspective -- to change the relationship, the user navigates to the related entity and edits it there.

**Examples:** Employee.DirectReports, Employee.Goals, Department.Employees, Department.ChildDepartments, Goal.ChildGoals

**Behaviour:**
- Always read-only regardless of form mode (view or edit)
- Expandable section with a count badge showing the number of items
- Collapsed by default to keep the form compact
- Expand to see a clickable list where each item shows a primary field and one detail field
- Clicking an item navigates to that entity's detail page

**Visual design:**
- Section header: label text + count badge (e.g., "Direct Reports (5)")
- Collapsed: just the header with a chevron-right icon
- Expanded: header with chevron-down icon + item list below
- Each item: primary text (left) + detail text (right, muted) + right-arrow icon

**Component parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| TItem | type param | The related entity type |
| Items | IEnumerable | The related collection |
| Label | string | Section header text (e.g., "Direct Reports") |
| DisplayFunc | Func | Returns primary display text per item |
| DetailFunc | Func | Returns detail text per item (e.g., title, status) |
| NavigateUrl | Func | Returns the navigation URL per item |
| DefaultExpanded | bool | Whether to start expanded (default: false) |

### Pattern 4: LinkableCollection (Editable Inverse Collection)
[^ toc](#table-of-contents)

**Purpose:** For inverse collections where the FK lives on the OTHER entity, but you want to be able to link/unlink existing entities from the current form. This modifies the child entity's FK to point to (or away from) the current entity.

**Examples:** Employee.DirectReports (updates child's ManagerId), Employee.Goals (updates child's EmployeeId), Department.Employees (updates child's DepartmentId)

**View mode:**
- Same as RelatedCollection: expandable section with count badge, collapsed by default, clickable list

**Edit mode:**
- Same expandable section but with a search bar at the top
- Search finds existing entities and shows them with their current assignment (e.g., "currently reports to James Nkosi")
- Clicking + on a search result links it (sets child.FK = currentEntity.Id)
- Each linked item has an X (unlink) button that clears the child's FK
- For Sage-owned FKs: HR Admin only, with amber warning banner

**Sage-owned considerations:**
- DirectReports modifies Employee.ManagerId (Sage-owned) -- HR Admin only with warning
- Goals modifies Goal.EmployeeId (not Sage-owned) -- available to all authorized users

**Component parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| TItem | type param | The related entity type |
| Items | IEnumerable | Current linked items |
| Label | string | Section header text |
| SearchFunc | Func | Async search function returning candidate entities |
| DisplayFunc | Func | Returns primary display text per item |
| DetailFunc | Func | Returns detail text per item (optional) |
| CurrentAssignmentFunc | Func | Returns current assignment text shown in search results (optional) |
| NavigateUrl | Func | Returns the navigation URL per item |
| OnLink | EventCallback | Fires when a search result is linked (sets child.FK = currentEntity.Id) |
| OnUnlink | EventCallback | Fires when a linked item is unlinked (clears child.FK) |
| ReadOnly | bool | Disables editing -- renders as RelatedCollection (view mode only) |
| ShowOverrideWarning | bool | Shows the Sage override amber warning |
| DefaultExpanded | bool | Whether to start expanded (default: false) |

### Pattern 5: Click-to-Edit (Inline Field Editor)
[^ toc](#table-of-contents)

**Purpose:** For editing individual scalar fields directly in place, without switching to a separate edit mode layout. Maintains the visual flow of the form while enabling editing.

**Five states:**

| # | State | Appearance | Behaviour |
|---|-------|------------|-----------|
| 1 | View mode | Plain text, blue links for navigable values | No edit affordances visible |
| 2 | Edit mode (resting) | Value shown with dashed underline (blue, `text-decoration-style: dashed`) and subtle pencil icon on hover. Light blue background on hover | Signals "I'm editable, click me" |
| 3 | Edit mode (active/editing) | Clicked field transforms into an inline input (MudTextField, MudSelect, MudChipSet, etc.). Other fields stay as text. X button to cancel | Escape key also cancels |
| 4 | Dirty | Field has been modified but not yet saved. Small amber dot or colour change indicates pending changes | Value differs from last-saved state |
| 5 | Saved | After Save button is clicked, all dirty fields are persisted in a single API call | Returns to edit mode (resting) with updated values |

**Tab rotation:**
- Pressing Tab in an active editing field: closes current field, opens the next editable field on the form
- Shift+Tab goes backward
- Fields are ordered top-to-bottom, left-to-right as they appear on the form
- Requires a tracked list of editable field IDs

**Batch save (not auto-save):**
- Changes accumulate in component state as "dirty" fields
- A dirty indicator shows which fields have pending changes
- The Save button persists all changes in one API call
- This avoids chatty per-field API calls

**Sage tooltip:**
- Sage-synced fields show a small amber info icon (i) instead of "Synced from Sage" text labels
- Hover shows tooltip: "Synced from Sage. Changes may be overwritten on next sync."
- Applied to all Sage fields across all entity forms

**Input types by field:**

| Field Type | Edit Control |
|---|---|
| string | MudTextField (inline, dense) |
| string? (nullable) | MudTextField with clear button |
| enum | MudSelect (inline, dense) |
| [Flags] enum | MudChipSet (multi-select) |
| Guid? (FK) | EntitySelector (inline search) |
| DateTime | MudDatePicker (inline) |
| int/decimal | MudNumericField (inline) |
| bool | MudCheckBox (inline) |

**Component: ClickToEditField<T>**

| Parameter | Type | Description |
|-----------|------|-------------|
| Value | T | Current value |
| ValueChanged | EventCallback<T> | Fires when user modifies |
| DisplayFunc | Func<T, string> | Format for display |
| Label | string | Shown in bracket after value |
| ReadOnly | bool | Disables editing |
| EditTemplate | RenderFragment | Custom edit control |
| IsDirty | bool (output) | Indicates pending changes |
| FieldOrder | int | For Tab rotation |

**Applicability:**
- Employee: Title (read-only), Role, PhoneNumber, PreferredChannel, Department (FK), Manager (FK)
- Department: Name (read-only), HeadId (FK)
- Goal: Title, Description, Type, Status, Weight, DueDate, EmployeeId (FK), ParentGoalId (FK)
- All future entity forms

## Sage Override UX
[^ toc](#table-of-contents)

Sage-owned fields require special handling because Sage is the system of record. Changes made in PMS may be overwritten on the next data sync. The UX must make this clear while still allowing HR Admins to make urgent corrections.

**View mode (all users):**
- Clickable link to the related entity -- same rendering for everyone

**Edit mode (non-HR-Admin):**
- Read-only text displaying the current value
- Small "Synced from Sage" label below the field in muted text
- No selector or edit controls rendered

**Edit mode (HR Admin):**
- Full EntitySelector component
- Amber warning banner above or below the field
- Warning text: "This field is synced from Sage. Changes made here will take effect immediately but may be overwritten on the next data sync. To make permanent, also update the record in Sage."
- The warning uses an amber colour scheme (background #fef3c7, border #f59e0b, text #92400e) to convey caution without blocking the action

**Sage-owned fields in the current data model:**

| Entity | Field | FK Target |
|--------|-------|-----------|
| Employee | ManagerId | Employee |
| Employee | DepartmentId | Department |
| Department | ParentDepartmentId | Department |

## Application to Entities
[^ toc](#table-of-contents)

### Employee Form
[^ toc](#table-of-contents)

| Field | Pattern | Component | Notes |
|-------|---------|-----------|-------|
| Manager | EntitySelector | EntitySelector of Employee | Sage-owned. Read-only for non-HR-Admin. HR Admin: selector with override warning |
| Department | EntitySelector | EntitySelector of Department | Sage-owned. Read-only for non-HR-Admin. HR Admin: selector with override warning |
| Direct Reports | LinkableCollection | LinkableCollection of Employee | Sage-owned (modifies child ManagerId). HR Admin: search-to-link with override warning. Others: read-only. Shows name + job title |
| Goals | LinkableCollection | LinkableCollection of Goal | Search-to-link/unlink. Shows title + status badge. Available to all authorized users |
| | | **WhatsApp Access** (sub-section under System Settings, HR Admin only) | |
| PIN Status | Read-only chip | MudChip | Displays "Set" (green) or "Not Set" (gray) based on whether PinHash is populated |
| Failed PIN Attempts | Read-only field | field-value | Current consecutive failed PIN attempt count |
| Account Locked | Read-only chip | MudChip | Displays "Locked" (red) with remaining time or "Unlocked" (green) based on PinLockedUntil |
| Reset PIN | Action button | MudButton | Clears PinHash and resets PinFailedAttempts to 0. Calls `PUT /api/v1/employees/{id}/reset-pin` |
| Unlock | Action button | MudButton | Clears PinLockedUntil and resets PinFailedAttempts to 0. Calls `PUT /api/v1/employees/{id}/unlock`. Disabled when account is not locked |

### Department Form
[^ toc](#table-of-contents)

| Field | Pattern | Component | Notes |
|-------|---------|-----------|-------|
| Head | EntitySelector | EntitySelector of Employee | Replaces current MudSelect dropdown. Searchable with rich preview |
| Parent Department | EntitySelector | EntitySelector of Department | Sage-owned. Read-only for non-HR-Admin. HR Admin: future override capability |
| Employees | LinkableCollection | LinkableCollection of Employee | Sage-owned (modifies child DepartmentId). HR Admin: search-to-link with override warning. Others: read-only. Shows name + job title |
| Child Departments | RelatedCollection | RelatedCollection of Department | Shows name + head name. Collapsed by default |

### Goal Form
[^ toc](#table-of-contents)

| Field | Pattern | Component | Notes |
|-------|---------|-----------|-------|
| Employee | EntitySelector | EntitySelector of Employee | Immutable after creation. View mode shows clickable link only |
| Parent Goal | EntitySelector | EntitySelector of Goal | NEW -- currently hidden. Editable only in Draft status. Shows title + owner in dropdown |
| Key Results | InlineChildEditor | InlineChildEditor of KeyResult | Replaces current bespoke inline form. Editable in Draft/Active status |
| Child Goals | RelatedCollection | RelatedCollection of Goal | NEW -- currently hidden. Shows title + status badge. Collapsed by default |

## Form Styling Standard
[^ toc](#table-of-contents)

All entity detail/edit pages must use the `.pms-form` CSS class to ensure visual consistency. This replaces the current inconsistent mix of MudBlazor default spacing and ad-hoc overrides.

### Layout Rules
[^ toc](#table-of-contents)

- Two-column grid for scalar fields (single column for full-width fields like descriptions)
- Sections separated by subtle 1px dividers (`#e5e7eb`) with 20px top and bottom margin
- Section headers: 13px font size, semibold (600 weight), `#374151` colour
- Overall form max-width: 900px or container-appropriate
- RelatedCollection and LinkableCollection sections appear after all editable fields, grouped at the bottom

### Field Styling
[^ toc](#table-of-contents)

- Label: 11px, uppercase, `#6b7280`, 600 weight, `0.05em` letter-spacing
- Value (view mode): 14px, default text colour, links in `#2563eb`
- Input (edit mode): 1px border `#d1d5db`, 6px border-radius, 13px text, 6-8px padding
- Error text: 12px, `#dc2626`, displayed below the input

### Spacing Rules
[^ toc](#table-of-contents)

- Compact -- override MudBlazor default padding which adds excessive whitespace
- Section dividers: 20px margin top and bottom
- Grid gap: 12px vertical, 20px horizontal
- Field margin-bottom: 12px
- No oversized spacing between fields or sections
- InlineChildEditor table: 8px cell padding, compact row height

### CSS Approach
[^ toc](#table-of-contents)

- `.pms-form` class applied to the outermost container of all entity detail forms
- All form styles defined in `wwwroot/css/app.css`
- MudBlazor component overrides scoped within `.pms-form` context to avoid global side effects
- Example overrides: `.pms-form .mud-input` for input sizing, `.pms-form .mud-table` for compact table rows

```css
/* Illustrative -- not final implementation */
.pms-form {
  max-width: 900px;
}
.pms-form .field-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 12px 20px;
}
.pms-form .field-label {
  font-size: 11px;
  font-weight: 600;
  text-transform: uppercase;
  color: #6b7280;
  letter-spacing: 0.05em;
  margin-bottom: 4px;
}
.pms-form .field-value {
  font-size: 14px;
}
.pms-form .section-divider {
  border-top: 1px solid #e5e7eb;
  margin: 20px 0;
}
.pms-form .section-header {
  font-size: 13px;
  font-weight: 600;
  color: #374151;
  margin-bottom: 12px;
}
```

## Component File Structure
[^ toc](#table-of-contents)

```
src/PMS.Web/Components/
  EntitySelector.razor            -- Zero-to-one FK selector with search + preview
  EntitySelector.razor.cs         -- Code-behind with parameters and search logic
  InlineChildEditor.razor         -- One-to-many owned child inline CRUD table
  InlineChildEditor.razor.cs      -- Code-behind with column rendering and add/delete
  RelatedCollection.razor         -- Read-only inverse collection with expand/collapse
  RelatedCollection.razor.cs      -- Code-behind with expand state and navigation
  LinkableCollection.razor        -- Editable inverse collection with search-to-link, X-to-unlink
  LinkableCollection.razor.cs     -- Code-behind with search, link/unlink callbacks
  ClickToEditField.razor          -- Inline field editor with five-state lifecycle
  ClickToEditField.razor.cs       -- Code-behind with Tab rotation, dirty tracking, cancel/save
```

Each component is a generic Blazor component (`@typeparam TItem` or `@typeparam T`) placed in the shared `Components` folder so all entity pages can reference them. No per-entity copies -- one component serves all use cases via parameters.

## Key Changes from Current State
[^ toc](#table-of-contents)

| Area | Current | After |
|------|---------|-------|
| Employee Manager/Department | Not editable in web UI | EntitySelector for HR Admin with Sage warning |
| Department Head | MudSelect dropdown (loads all employees) | EntitySelector with server-side search + rich preview |
| Goal.ParentGoal | Hidden (parking lot) | Visible and editable in Draft status |
| Goal.ChildGoals | Hidden | Visible as RelatedCollection |
| Employee.DirectReports | Not shown on employee form | RelatedCollection with expand/collapse |
| Employee.Goals | Not shown on employee form | RelatedCollection with expand/collapse |
| Department.Employees | Shown inconsistently | RelatedCollection with expand/collapse |
| Department.ChildDepartments | Not shown | RelatedCollection with expand/collapse |
| Key Results editing | Bespoke inline form per goal page | InlineChildEditor (generic, reusable) |
| Form styling | Inconsistent MudBlazor defaults | `.pms-form` standard with compact layout |
| Sage-owned field editing | Not possible | HR Admin override with amber warning |
| Employee.DirectReports | Read-only list (RelatedCollection) | LinkableCollection -- HR Admin can search-to-link/unlink with Sage warning |
| Employee.Goals | Read-only list (RelatedCollection) | LinkableCollection -- search-to-link/unlink goals |
| Department.Employees | Read-only list (RelatedCollection) | LinkableCollection -- HR Admin can search-to-link/unlink with Sage warning |
