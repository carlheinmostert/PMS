# CRUD Entity Form Standard -- Design Spec

## Version History
[^ toc](#table-of-contents)

| Version | Date | Summary |
|---------|------|---------|
| 1.0 | 2026-03-22 | Initial spec: three relationship editing patterns (EntitySelector, InlineChildEditor, RelatedCollection), Sage override UX, form styling standard, per-entity application matrix |
| 1.1 | 2026-03-22 | Renamed from "Relationship Editing & Form Standards" to "CRUD Entity Form Standard" to reflect broader scope as the central reference for all entity form conventions |
| 1.2 | 2026-03-23 | Added Pattern 4: LinkableCollection for editable inverse collections (search-to-link, X-to-unlink). Updated Employee, Department, Goal entity tables. |
| 1.3 | 2026-03-23 | Added Pattern 5: Click-to-Edit (Inline Field Editor) for editing scalar fields in place without switching to a separate edit layout. Five states (view, edit resting, active editing, dirty, saved), Tab rotation, batch save, Sage tooltip convention. Updated overview to five reusable components. |
| 1.4 | 2026-03-23 | Added Pattern 6: Embedded Form Interface (IEmbeddedForm) for hosting entity detail forms inside container components (e.g., organogram detail panel). Defines interface contract, Embedded parameter convention, and StateHasChanged requirement. |
| 1.5 | 2026-03-24 | Added Patterns 6-8 (Free-Form Date Input, Post-Creation List Highlight, Active Filter Indicators). Updated Patterns 2 and 5 with keyboard-first editing, Immediate binding, field-specific parsers, InlineChildEditor click-to-edit affordances. |

## Table of Contents

- [Version History](#version-history)
- [Overview](#overview)
- [Goals](#goals)
- [Non-Goals](#non-goals)
- [Form Mode Conventions](#form-mode-conventions)
- [Grid Conventions](#grid-conventions)
- [Navigation Conventions](#navigation-conventions)
- [Relationship Editing Patterns](#relationship-editing-patterns)
  - [Pattern 1: EntitySelector (Zero-to-One)](#pattern-1-entityselector-zero-to-one)
  - [Pattern 2: InlineChildEditor (One-to-Many Owned)](#pattern-2-inlinechildeditor-one-to-many-owned)
  - [Pattern 3: RelatedCollection (Read-Only Inverse)](#pattern-3-relatedcollection-read-only-inverse)
  - [Pattern 4: LinkableCollection (Editable Inverse Collection)](#pattern-4-linkablecollection-editable-inverse-collection)
  - [Pattern 5: Click-to-Edit (Inline Field Editor)](#pattern-5-click-to-edit-inline-field-editor)
    - [Keyboard-First Principle](#keyboard-first-principle)
    - [Immediate Binding](#immediate-binding)
    - [Field-Specific Parsers](#field-specific-parsers)
    - [preventDefault Ban](#preventdefault-ban)
  - [Pattern 6: Free-Form Date Input](#pattern-6-free-form-date-input)
  - [Pattern 7: Post-Creation List Highlight](#pattern-7-post-creation-list-highlight)
  - [Pattern 8: Active Filter Indicators](#pattern-8-active-filter-indicators)
  - [Pattern 9: Embedded Form Interface (IEmbeddedForm)](#pattern-9-embedded-form-interface-iembeddedform)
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

Central reference for all standards governing entity create/read/update/delete forms in PMS. Covers form mode conventions, grid conventions, navigation conventions, relationship editing patterns, form styling, layout rules, and any future form-related standards. Nine patterns -- five reusable Blazor components, three cross-cutting UX patterns, plus one interface -- handle all relationship types, inline field editing, date input, post-creation feedback, filter indicators, and embedded form hosting. A form styling standard ensures visual consistency. All three form modes (New, View, Edit) use the same Click-to-Edit components for a unified editing experience.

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

## Form Mode Conventions
[^ toc](#table-of-contents)

All three form modes -- New, View, and Edit -- use the same Click-to-Edit components (ClickToEditField, InlineChildEditor). There is no separate "edit layout" vs "view layout". The mode parameter controls whether fields are interactive or read-only.

**New mode:**
- All ClickToEditField instances render in their resting (editable) state, but fields start closed (not actively editing)
- Auto-focus the first editable field on page load so the user can start typing immediately
- The primary action button says "Save" (not "Create") -- consistent across all modes
- After save, navigate to the list page (not the detail page)

**View mode:**
- All ClickToEditField instances render as plain text (state 1: view)
- No edit affordances visible (no dashed underline, no pencil icon)
- Navigation links (FKs) remain clickable

**Edit mode:**
- All ClickToEditField instances render in resting state (state 2: dashed underline, pencil on hover)
- Click to open any field for editing
- Save button persists all dirty fields in a single API call

**Same-component navigation:**
- When navigating from one entity detail to another of the same type (e.g., clicking a parent goal link from a goal detail page), the URL changes but the component instance is reused by Blazor
- The form must override `OnParametersSetAsync` to detect the ID change and reload data
- Pattern: compare incoming `Id` parameter against current, re-fetch if different

## Grid Conventions
[^ toc](#table-of-contents)

Entity list pages (grids) follow these conventions for filter indicators and toolbar actions.

**Active filter indicators:**
- Column filter icons use `Color.Error` (red) when that column has an active filter value
- This provides a clear visual signal showing which columns are currently filtered
- Icons revert to default colour when the filter is cleared

**Clear Filters button:**
- A "Clear Filters" button appears in the grid toolbar when any column filter is active
- Clicking it resets all column filters to their default (empty) state
- The button is hidden when no filters are active

**No default status filter:**
- Grids must not apply a default filter to the Status column (or any column)
- The user sees all records on first load and applies filters explicitly

## Navigation Conventions
[^ toc](#table-of-contents)

**Post-save navigation:**
- After a successful save on New or Edit mode, navigate to the entity list page (not the detail page)
- Use `NavigationManager.NavigateTo("/entities", forceLoad: true)` to ensure a clean page state
- The `forceLoad: true` parameter is required to avoid stale component state when navigating back to a page that may already be in the component tree

**Same-component navigation:**
- Entity detail pages must handle same-component navigation via `OnParametersSetAsync`
- When the `Id` route parameter changes (e.g., navigating from one goal to another), the component must detect this and reload data
- Do NOT rely on `OnInitializedAsync` alone -- it only runs once per component instance

**Force-load rationale:**
- Blazor WASM reuses component instances when navigating between routes handled by the same component
- Without `forceLoad: true`, navigating from a detail page back to the list may show stale data or retain previous form state
- This is a deliberate trade-off: a full page reload is acceptable after a save operation to guarantee clean state

## Relationship Editing Patterns
[^ toc](#table-of-contents)

Nine patterns cover every entity relationship, field editing, and form embedding need in the PMS data model. Patterns 1-4 handle relationships, Pattern 5 handles inline scalar field editing, Patterns 6-8 handle cross-cutting UX concerns (date input, post-creation feedback, filter indicators), and Pattern 9 handles embedding forms in container components.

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
- Cells use click-to-edit behaviour matching the ClickToEditField pattern:
  - Resting state: value shown with dashed underline and pencil icon on hover
  - Click to open inline input for that cell
  - Escape closes the active cell without saving
  - Tab moves to the next cell in the row, then wraps to the first cell of the next row
  - Shift+Tab goes backward across cells and rows
- "Add" button below the table to append a new row with default values
- New rows auto-focus the first editable cell so the user can start typing immediately
- Delete button (trash icon) on each row
- New rows are added to the parent's collection and saved with the parent
- All input controls inside cells MUST use `Immediate="true"` for consistent dirty tracking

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
| Placeholder | string | Instructive placeholder shown in empty cells (e.g., "Enter key result title") |

**Click-to-edit visual affordances:**
- Cells in edit mode use the shared `cte-display`, `cte-editing`, `cte-pencil`, and `cte-cancel` CSS classes (defined in [CSS Approach](#css-approach))
- Resting state: dashed underline signals editability, pencil icon appears on hover
- Active editing state: inline input replaces the cell content
- Cancel (X) button or Escape key reverts the cell to its previous value

**`Placeholder` property on `ColumnDefinition<TItem>`:**
- Every column should specify a `Placeholder` string for instructive empty cell text
- Shown when the cell has no value and is in resting (not actively editing) state
- Uses the `.cte-placeholder` CSS class for muted italic styling
- Examples: "Enter key result title", "Set target value", "Select unit"

**`Immediate="true"` required on all input components:**
- All MudTextField, MudNumericField, and MudSelect controls rendered inside InlineChildEditor cells MUST use `Immediate="true"`
- This ensures the bound value updates on every keystroke, not just on blur
- Without Immediate, Tab-to-next-cell loses the value the user just typed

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

**Auto-focus:**
- When a field enters active editing state (state 3), the input control receives focus automatically
- In New mode, the first editable field (by FieldOrder) auto-focuses on page load
- Field order must match the visual layout of the form (top-to-bottom, left-to-right)

**PlaceholderText parameter:**
- Every ClickToEditField should specify an instructive PlaceholderText value
- Placeholders guide the user on what to enter (e.g., "Enter goal title", "Select a department", "Set target value")
- Shown inside the input control when the field is empty and in active editing state
- Do NOT use generic placeholders like "Enter value" -- be specific to the field

**Immediate binding:**
- All input controls inside ClickToEditField MUST use `Immediate="true"`
- This ensures the bound value updates on every keystroke, not just on blur
- Required for dirty-state tracking to work correctly while the user is still typing
- Without Immediate, the dirty indicator only appears after the user clicks away from the field

**WARNING -- @onkeydown:preventDefault:**
- Do NOT use `@onkeydown:preventDefault` on input elements that handle Tab/Escape
- Adding `@onkeydown:preventDefault` blocks ALL default key behaviour including normal character typing
- Instead, call `preventDefault` selectively in the `@onkeydown` handler only for the specific keys you want to intercept (Tab, Escape)
- Use `args.Key` checking in the C# handler and call `JSRuntime.InvokeVoidAsync("eval", "event.preventDefault()")` only for intercepted keys, or use a JS interop approach

**Tab rotation:**
- Pressing Tab in an active editing field: closes current field, opens the next editable field on the form
- Shift+Tab goes backward
- Fields are ordered top-to-bottom, left-to-right as they appear on the form
- Field order MUST match visual layout -- do not assign arbitrary FieldOrder values
- Requires a tracked list of editable field IDs

**HideCancel parameter:**
- When `HideCancel="true"`, the X (cancel) button is not rendered in the active editing state
- Escape key still works to cancel -- HideCancel only hides the visual button
- Useful for compact layouts where the cancel button adds visual clutter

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
| PlaceholderText | string | Instructive placeholder shown when field is empty and in edit state (e.g., "Enter goal title") |
| ReadOnly | bool | Disables editing |
| EditTemplate | RenderFragment | Custom edit control -- all inputs inside MUST use Immediate="true" |
| IsDirty | bool (output) | Indicates pending changes |
| FieldOrder | int | For Tab rotation -- must match visual layout order |
| HideCancel | bool | Hides the X cancel button in active editing state (Escape still works) |

**Applicability:**
- Employee: Title (read-only), Role, PhoneNumber, PreferredChannel, Department (FK), Manager (FK)
- Department: Name (read-only), HeadId (FK)
- Goal: Title, Description, Type, Status, Weight, DueDate, EmployeeId (FK), ParentGoalId (FK)
- All future entity forms

#### Keyboard-First Principle
[^ toc](#table-of-contents)

All form interactions must be completable via keyboard. Mouse is a fallback, not a requirement.

- Tab rotation across fields: pressing Tab in an active editing field closes the current field and opens the next editable field
- Shift+Tab goes backward
- Field order array must match the visual top-to-bottom, left-to-right layout of the form
- Auto-focus the first editable field on mode entry (New mode page load, or entering Edit mode)
- Date and select inputs must support keyboard entry -- no mouse-only pickers

#### Immediate Binding
[^ toc](#table-of-contents)

All MudTextField and MudNumericField controls inside ClickToEditField MUST use `Immediate="true"`.

- Without Immediate, the bound value only updates on blur (focus loss)
- When the user presses Tab, the field loses focus and the Tab handler fires -- but the new value has not yet been committed to the binding
- Result: Tab moves to the next field but the value the user just typed is lost
- With `Immediate="true"`, every keystroke updates the bound value, so Tab always captures the current input

#### Field-Specific Parsers
[^ toc](#table-of-contents)

When Tab leaves a field that has custom parsing logic (e.g., a date field with free-form text input), the parser must run in the Tab handler before advancing to the next field.

- Pattern: check `currentField` name in the Tab handler and call the appropriate parser
- Example: if `currentField == "DueDate"`, call `ParseDueDate()` before advancing
- If parsing fails, set the error state on the field but still advance (do not trap the user)
- The error state must be preserved when the field is re-opened for editing

#### preventDefault Ban
[^ toc](#table-of-contents)

Never use `@onkeydown:preventDefault` on form container divs.

- Adding `@onkeydown:preventDefault` to a container element blocks ALL default key behaviour for every child element
- This means normal character input stops working -- the user cannot type in text fields
- Instead, call `preventDefault` selectively in the C# `@onkeydown` handler only for specific keys (Tab, Escape) that need interception
- Use `args.Key` checking in the handler to decide which keys to intercept

### Pattern 6: Free-Form Date Input
[^ toc](#table-of-contents)

**Purpose:** Provide a keyboard-friendly date input that accepts multiple human-readable date formats, with a calendar picker as a fallback for mouse users.

**Implementation:**
- MudTextField for typing the date as text
- Hidden MudDatePicker (`PickerVariant.Dialog`) triggered by a calendar icon button for fallback
- Calendar icon rendered via `pms-date-icon-only` CSS class that hides the MudDatePicker's text input, leaving only the icon button visible

**Multi-format parsing via `ParseDueDate`:**

| Format | Example |
|--------|---------|
| d MMM yyyy | 5 Mar 2026 |
| dd MMM yyyy | 05 Mar 2026 |
| d MMMM yyyy | 5 March 2026 |
| dd MMMM yyyy | 05 March 2026 |
| yyyy-MM-dd | 2026-03-05 |
| dd/MM/yyyy | 05/03/2026 |
| d/M/yyyy | 5/3/2026 |
| d MMM | 5 Mar (assumes current year) |
| dd MMM | 05 Mar (assumes current year) |

**Validation:**
- Red error outline on invalid input (standard MudTextField error styling)
- Error state is preserved when the field is re-opened for editing -- invalid input is not silently discarded
- Display format normalized to "d MMM yyyy" (e.g., "5 Mar 2026") on successful parse

**Reusable for:** Goal DueDate, Review periods, PIP deadlines, any date field in the system.

### Pattern 7: Post-Creation List Highlight
[^ toc](#table-of-contents)

**Purpose:** After creating a new entity, navigate the user to the list page and visually highlight the newly created item so they can confirm it was added.

**Implementation:**
- After entity creation, navigate to the list with `?highlight={id}` query parameter
- Do NOT use `forceLoad: true` -- use standard Blazor navigation
- List component reads the parameter via `[SupplyParameterFromQuery(Name = "highlight")]`

**Highlight behaviour:**
- Move the highlighted item to index 0 in the list to ensure it appears on page 1 regardless of pagination or sort order
- Apply `pms-highlighted-row` CSS class to the row (amber background `#fef3c7`)
- JS interop scrolls to `.pms-highlighted-row` via `setTimeout` to ensure the DOM has rendered
- Row stays highlighted until the user navigates away from the page

**Reusable for:** Any entity creation flow -- Goals, Reviews, Feedback, PIPs, Competencies.

### Pattern 8: Active Filter Indicators
[^ toc](#table-of-contents)

**Purpose:** Provide clear visual feedback showing which column filters are active, with a one-click way to clear all filters.

**Filter icon colour:**
- Column filter icons use `Color.Error` (red) when their filter has active selections
- Icons revert to default colour when the filter is cleared

**Clear Filters button:**
- A "Clear Filters" button appears in the toolbar when `_hasActiveFilters` is true
- `_hasActiveFilters` computed as: `_statusFilters.Count > 0 || _typeFilters.Count > 0 || ...` (union of all filter sets)
- `ClearAllFilters()` method clears all filter sets and closes any open filter dropdowns

**No default filters on load:**
- All items are visible when the page first loads
- The user applies filters explicitly -- no pre-selected status or type filters

**Reusable for:** Any list/grid page with column filters.

### Pattern 9: Embedded Form Interface (IEmbeddedForm)
[^ toc](#table-of-contents)

**Purpose:** Allows any entity detail form to be hosted inside a container component (e.g., the organogram detail panel, a dialog, or a side sheet) with external edit/save/cancel controls. The container controls the form's lifecycle without knowing its internals.

**Interface contract:**

| Member | Type | Description |
|--------|------|-------------|
| IsEditMode | bool | True when the form is in edit mode |
| IsViewMode | bool | True when the form is in view mode |
| IsSaving | bool | True while a save operation is in progress |
| HasDirtyFields | bool | True when any field has been modified but not saved |
| EnterEditMode() | Task | Switches the form to edit mode |
| Save() | Task | Persists all dirty fields |
| CancelEdit() | Task | Reverts changes and returns to view mode |

**Embedded parameter convention:**
- Every form that implements IEmbeddedForm must also accept an `[Parameter] public bool Embedded { get; set; }` parameter
- When `Embedded=true`: hide the page header (title, breadcrumbs, standalone edit/save buttons) since the container provides these controls
- When `Embedded=false` (default): render the full standalone page with its own header and controls

**StateHasChanged requirement:**
- The explicit interface implementations MUST call `StateHasChanged()` after mutating form state
- Reason: when a parent component calls `EnterEditMode()` through the interface, only the parent's render cycle is triggered -- the child form does not re-render unless it calls `StateHasChanged()` on itself
- This is the standard Blazor pattern for cross-component state changes via interface calls

**Implementation pattern:**

```
@implements IEmbeddedForm

@code {
    [Parameter] public bool Embedded { get; set; }

    // Explicit interface implementations call StateHasChanged
    async Task IEmbeddedForm.EnterEditMode() { EnterEditMode(); StateHasChanged(); }
    async Task IEmbeddedForm.Save() { await Save(); StateHasChanged(); }
    async Task IEmbeddedForm.CancelEdit() { CancelEdit(); StateHasChanged(); }
}
```

**Container usage pattern:**
- The container holds an `IEmbeddedForm?` reference resolved from the child component's `@ref`
- Container renders edit/save/cancel buttons based on `IsViewMode`, `IsEditMode`, `HasDirtyFields`, `IsSaving`
- Container calls interface methods -- never directly manipulates child state

**Current implementations:**

| Form | Container | Notes |
|------|-----------|-------|
| EmployeeDetail | Organogram detail panel | Hides header, title bar controls edit/save/cancel |
| DepartmentDetail | Organogram detail panel | Same pattern |
| GoalDetail | (Available for future use) | Implements interface, not yet embedded anywhere |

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

**Goal-specific rules:**
- `CanEditProgress` (progress percentage on key results) is restricted to Active goals only -- Draft goals cannot have progress values, and Completed/Cancelled goals are locked
- Goal status transitions determine which fields become editable or locked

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

**Shared Click-to-Edit CSS classes (used by both ClickToEditField and InlineChildEditor):**

| Class | Purpose |
|-------|---------|
| `.cte-display` | Resting state container -- dashed underline, pointer cursor, hover background |
| `.cte-display:hover` | Light blue background + pencil icon visibility |
| `.cte-editing` | Active editing state container |
| `.cte-placeholder` | Placeholder text shown when a click-to-edit field has no value in resting state. Muted italic text that signals the field is empty and editable (e.g., "Click to set title"). Distinct from input placeholder which appears inside the input control during active editing. |
| `.cte-dirty` | Amber dot or colour indicator for fields with unsaved changes |
| `.cte-pencil` | Pencil icon shown on hover -- hidden by default, visible on `.cte-display:hover` |

These classes are shared between ClickToEditField and InlineChildEditor to ensure visual consistency. Both components use the same hover, editing, and placeholder styles. Define these classes once in `app.css`, not in component-scoped CSS.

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

/* Click-to-Edit shared styles */
.cte-display {
  cursor: pointer;
  border-bottom: 1px dashed #3b82f6;
  padding: 2px 4px;
  display: inline-flex;
  align-items: center;
  gap: 4px;
}
.cte-display:hover {
  background-color: #eff6ff;
}
.cte-placeholder {
  color: #9ca3af;
  font-style: italic;
  font-size: 13px;
}
.cte-pencil {
  opacity: 0;
  transition: opacity 0.15s;
  font-size: 14px;
  color: #6b7280;
}
.cte-display:hover .cte-pencil {
  opacity: 1;
}
.cte-dirty {
  position: relative;
}
.cte-dirty::after {
  content: '';
  width: 6px;
  height: 6px;
  background: #f59e0b;
  border-radius: 50%;
  position: absolute;
  top: 0;
  right: -8px;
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
  IEmbeddedForm.cs              -- Interface for embedding forms in container components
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
| Embedded form editing | Not supported | IEmbeddedForm interface allows entity forms to be hosted in panels/dialogs with external edit/save/cancel controls |
