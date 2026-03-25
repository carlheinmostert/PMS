# CRUD Entity Form Standard Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** Implement three reusable relationship editing components (EntitySelector, InlineChildEditor, RelatedCollection), a .pms-form CSS standard, and refactor all entity detail pages to use them.

**Architecture:** Three generic Blazor components in Components/ folder. CSS form standard in app.css. Each entity page refactored to use the components and new styling. HR Admin Sage override pattern built into EntitySelector.

**Tech Stack:** Blazor WASM, MudBlazor v9, C# generics

**Spec:** `docs/superpowers/specs/S3-2026-03-22-crud-entity-form-standard.md`

---

## Table of Contents

- [File Structure](#file-structure)
- [Task 1: .pms-form CSS Standard](#task-1-pms-form-css-standard)
- [Task 2: EntitySelector Component](#task-2-entityselector-component)
- [Task 3: RelatedCollection Component](#task-3-relatedcollection-component)
- [Task 4: InlineChildEditor Component](#task-4-inlinechildeditor-component)
- [Task 5: API Enhancements for Search](#task-5-api-enhancements-for-search)
- [Task 6: Model Updates](#task-6-model-updates)
- [Task 7: Refactor EmployeeDetail.razor](#task-7-refactor-employeedetailrazor)
- [Task 8: Refactor DepartmentDetail.razor](#task-8-refactor-departmentdetailrazor)
- [Task 9: Refactor GoalDetail.razor](#task-9-refactor-goaldetailrazor)
- [Task 10: Integration Testing](#task-10-integration-testing)
- [Dependency Graph](#dependency-graph)
- [Key Design Decisions](#key-design-decisions)

---

## File Structure
[^ toc](#table-of-contents)

```
src/PMS.Web/
  wwwroot/css/
    app.css                                # MODIFY - add .pms-form CSS standard
  Components/
    EntitySelector.razor                   # CREATE - generic FK selector (zero-to-one)
    EntitySelector.razor.cs                # CREATE - code-behind with search, preview, Sage override
    RelatedCollection.razor                # CREATE - read-only inverse collection with expand/collapse
    RelatedCollection.razor.cs             # CREATE - code-behind with expand state
    InlineChildEditor.razor                # CREATE - inline CRUD table for owned children
    InlineChildEditor.razor.cs             # CREATE - code-behind with column rendering, add/delete
    ColumnDefinition.cs                    # CREATE - column definition model for InlineChildEditor
  Models/
    EmployeeModels.cs                      # MODIFY - add Title to EmployeeSummaryModel, add Goals list to EmployeeDetailModel
    DepartmentModels.cs                    # MODIFY - add ChildDepartments to DepartmentDetailModel, add DepartmentSummaryModel
    GoalModels.cs                          # MODIFY - add ParentGoalId/Name, ChildGoals, EmployeeName to GoalDetailDto
  Pages/
    Employees/
      EmployeeDetail.razor                 # MODIFY - apply .pms-form, use EntitySelector + RelatedCollection
    Departments/
      DepartmentDetail.razor               # MODIFY - apply .pms-form, use EntitySelector + RelatedCollection
    Goals/
      GoalDetail.razor                     # MODIFY - apply .pms-form, use EntitySelector + InlineChildEditor + RelatedCollection

src/PMS.Api/
  Controllers/
    EmployeesController.cs                 # MODIFY - add search endpoint (GET with ?search= query param)
    DepartmentsController.cs               # MODIFY - add search endpoint, include ChildDepartments in detail
    GoalsController.cs                     # MODIFY - add search endpoint, include ParentGoal + ChildGoals in detail

src/PMS.Application/
  Employees/
    DTOs/EmployeeDto.cs                    # MODIFY - add Title to EmployeeSummaryDto, add Goals to EmployeeDetailDto
  Departments/
    DTOs/DepartmentDto.cs                  # MODIFY - add ChildDepartments to DepartmentDetailDto, add DepartmentSummaryDto
  Goals/
    DTOs/GoalDetailDto.cs                  # MODIFY - add ParentGoalId/Name, ChildGoals to GoalDetailDto
```

---

## Task 1: .pms-form CSS Standard
[^ toc](#table-of-contents)

**Purpose:** Establish the visual foundation all entity forms will use. No component changes -- just CSS.

**Files:**
- MODIFY: `src/PMS.Web/wwwroot/css/app.css`

**Steps:**

- [x] Add the `.pms-form` container class with `max-width: 900px`
- [x] Add `.pms-form .field-grid` with two-column CSS grid layout (`grid-template-columns: 1fr 1fr; gap: 12px 20px`)
- [x] Add `.pms-form .field-full` for full-width fields spanning both columns (`grid-column: 1 / -1`)
- [x] Add `.pms-form .field-label` for compact uppercase labels (11px, 600 weight, #6b7280, 0.05em letter-spacing, uppercase)
- [x] Add `.pms-form .field-value` for view-mode values (14px, default text color)
- [x] Add `.pms-form .field-value a` for clickable links (#2563eb)
- [x] Add `.pms-form .section-divider` (1px solid #e5e7eb, 20px margin top/bottom)
- [x] Add `.pms-form .section-header` (13px, 600 weight, #374151, 12px margin-bottom)
- [x] Add MudBlazor overrides scoped to `.pms-form`:
  - `.pms-form .mud-input` -- compact input sizing (13px text, 6-8px padding, 6px border-radius)
  - `.pms-form .mud-table` -- compact row height (8px cell padding)
  - `.pms-form .mud-input-control` -- reduce bottom margin
- [x] Add `.pms-form .sage-warning` for the amber Sage override banner (background #fef3c7, border-left 3px solid #f59e0b, color #92400e, padding 12px)
- [x] Add `.pms-form .sage-label` for "Synced from Sage" muted text (11px, italic, #9ca3af)

**Acceptance criteria:**
- CSS compiles without errors
- No global MudBlazor overrides -- all scoped to `.pms-form`
- Existing pages unaffected until they adopt the class

---

## Task 2: EntitySelector Component
[^ toc](#table-of-contents)

**Purpose:** Generic zero-to-one FK selector with search, preview, clickable link in view mode, and Sage override warning.

**Files:**
- CREATE: `src/PMS.Web/Components/EntitySelector.razor`
- CREATE: `src/PMS.Web/Components/EntitySelector.razor.cs`

**Steps:**

- [x] Create `EntitySelector.razor.cs` code-behind with `@typeparam TItem`:
  - Parameters: `Value` (Guid?), `ValueChanged` (EventCallback<Guid?>), `SearchFunc` (Func<string, Task<IEnumerable<TItem>>>), `DisplayFunc` (Func<TItem, string>), `DetailFunc` (Func<TItem, string>), `Label` (string), `ReadOnly` (bool), `ShowOverrideWarning` (bool), `NavigateUrl` (Func<TItem, string>), `IdFunc` (Func<TItem, Guid>)
  - Private state: `_searchText` (string), `_selectedItem` (TItem?), `_searchResults` (IEnumerable<TItem>)
  - Method `OnSearchAsync(string searchText)` -- debounce 300ms, min 2 chars, call SearchFunc
  - Method `OnItemSelected(TItem item)` -- set Value via ValueChanged, store _selectedItem
  - Method `Clear()` -- set Value to null via ValueChanged, clear _selectedItem
  - On `OnParametersSetAsync`: if Value has a value and _selectedItem is null, try to resolve the display using an initial load callback
- [x] Create `EntitySelector.razor` template:
  - **View mode** (ReadOnly=true, ShowOverrideWarning=false): render `.field-label` with Label text, then `.field-value` with either a clickable `<a>` link using NavigateUrl or "--" if Value is null
  - **Sage read-only** (ReadOnly=true, ShowOverrideWarning=false, but `SageLabel` param is set): same as view mode but append `.sage-label` "Synced from Sage" text below
  - **Edit mode** (ReadOnly=false, ShowOverrideWarning=false): render MudAutocomplete with SearchFunc binding, rich dropdown items using DisplayFunc + DetailFunc, clear button (X icon), and compact preview card below showing selected item details
  - **Sage override** (ReadOnly=false, ShowOverrideWarning=true): same as edit mode but render `.sage-warning` banner with the warning text from the spec
- [x] Add `SageLabel` parameter (bool, default false) -- when true and ReadOnly, show "Synced from Sage" below the value
- [x] Add `InitialDisplayText` parameter (string?) -- for pre-populating the display when we already have the text from the parent DTO (avoids needing a separate load call)

**Acceptance criteria:**
- Component renders correctly in all four modes (view, sage-readonly, edit, sage-override)
- MudAutocomplete search fires after 2+ characters with 300ms debounce
- Clicking the link in view mode navigates to the entity
- Clear button resets value to null
- Component compiles with `@typeparam TItem`

---

## Task 3: RelatedCollection Component
[^ toc](#table-of-contents)

**Purpose:** Read-only expandable section for inverse collections (where the FK lives on the OTHER entity).

**Files:**
- CREATE: `src/PMS.Web/Components/RelatedCollection.razor`
- CREATE: `src/PMS.Web/Components/RelatedCollection.razor.cs`

**Steps:**

- [x] Create `RelatedCollection.razor.cs` code-behind with `@typeparam TItem`:
  - Parameters: `Items` (IEnumerable<TItem>), `Label` (string), `DisplayFunc` (Func<TItem, string>), `DetailFunc` (Func<TItem, string>?), `NavigateUrl` (Func<TItem, string>), `DefaultExpanded` (bool, default false)
  - Private state: `_expanded` (bool, initialized from DefaultExpanded)
  - Property `Count` -- Items?.Count() ?? 0
  - Method `Toggle()` -- flip _expanded
- [x] Create `RelatedCollection.razor` template:
  - Section header row: clickable div with chevron icon (ChevronRight when collapsed, ExpandMore when expanded), Label text, MudChip count badge showing item count
  - If count is 0: show header with "0" badge, no expand behavior, show muted "None" text
  - Expanded content: MudList with each item as a clickable MudListItem
  - Each item row: primary text via DisplayFunc (left), detail text via DetailFunc (right, muted color), ChevronRight icon (far right)
  - Clicking an item navigates via NavigateUrl
- [x] Style using standard `.pms-form .section-header` for the header

**Acceptance criteria:**
- Collapsed by default (unless DefaultExpanded=true)
- Click header to expand/collapse
- Count badge always visible showing item count
- Each item is clickable and navigates to the correct URL
- Empty collection shows "0" badge and "None" text
- Component compiles with `@typeparam TItem`

---

## Task 4: InlineChildEditor Component
[^ toc](#table-of-contents)

**Purpose:** Generic inline CRUD table for one-to-many owned children (e.g., Goal -> KeyResults).

**Files:**
- CREATE: `src/PMS.Web/Components/InlineChildEditor.razor`
- CREATE: `src/PMS.Web/Components/InlineChildEditor.razor.cs`
- CREATE: `src/PMS.Web/Components/ColumnDefinition.cs`

**Steps:**

- [x] Create `ColumnDefinition.cs` model:
  ```csharp
  public enum ColumnType { Text, Number, Decimal, Select, Boolean }

  public class ColumnDefinition<TItem>
  {
      public string Header { get; set; } = "";
      public ColumnType ColumnType { get; set; } = ColumnType.Text;
      public string Width { get; set; } = "1fr";
      public Func<TItem, object?> GetValue { get; set; } = _ => null;
      public Action<TItem, object?> SetValue { get; set; } = (_, _) => { };
      public List<SelectOption>? Options { get; set; }
      public string? Format { get; set; }
  }

  public class SelectOption
  {
      public string Value { get; set; } = "";
      public string Label { get; set; } = "";
  }
  ```
- [x] Create `InlineChildEditor.razor.cs` code-behind with `@typeparam TItem`:
  - Parameters: `Items` (List<TItem>), `ItemsChanged` (EventCallback<List<TItem>>), `Columns` (List<ColumnDefinition<TItem>>), `OnAdd` (Func<TItem>), `ReadOnly` (bool), `AddLabel` (string, default "Add item")
  - Method `AddRow()` -- call OnAdd(), append to Items, invoke ItemsChanged
  - Method `DeleteRow(int index)` -- remove from Items at index, invoke ItemsChanged
- [x] Create `InlineChildEditor.razor` template:
  - **View mode** (ReadOnly=true): HTML table with `.pms-form` styling, column headers from Columns[].Header, read-only cell values using GetValue + format
  - **Edit mode** (ReadOnly=false): same table but cells render the appropriate MudBlazor input based on ColumnType:
    - Text: MudTextField (dense, no label)
    - Number: MudNumericField<int> (dense, no label)
    - Decimal: MudNumericField<decimal> (dense, no label, with Format)
    - Select: MudSelect with Options list (dense, no label)
    - Boolean: MudCheckBox (dense)
  - Each edit row has a delete icon button (trash) in the last column
  - Below the table: "Add" button with AddLabel text and plus icon (only in edit mode)
  - If Items is empty in view mode: show muted "None" text
- [x] Grid layout using CSS grid with column widths from Columns[].Width + auto (for delete button column in edit mode)

**Acceptance criteria:**
- View mode shows read-only table with formatted values
- Edit mode shows editable cells with correct input types per column
- Add button creates new row using OnAdd factory
- Delete button removes row from list
- Empty state shows "None" in view mode, just the add button in edit mode
- Component compiles with `@typeparam TItem`

---

## Task 5: API Enhancements for Search
[^ toc](#table-of-contents)

**Purpose:** EntitySelector needs server-side search endpoints. The existing list endpoints load all records without filtering by text. Add `?search=` query parameter support.

**Files:**
- MODIFY: `src/PMS.Api/Controllers/EmployeesController.cs`
- MODIFY: `src/PMS.Api/Controllers/DepartmentsController.cs`
- MODIFY: `src/PMS.Api/Controllers/GoalsController.cs`
- MODIFY: `src/PMS.Api/Controllers/DepartmentsController.cs` (detail endpoint -- include ChildDepartments)
- MODIFY: `src/PMS.Api/Controllers/GoalsController.cs` (detail endpoint -- include ParentGoal + ChildGoals)
- MODIFY: `src/PMS.Api/Controllers/EmployeesController.cs` (detail endpoint -- include Goals list, not just count)

**Steps:**

- [x] Add `[FromQuery] string? search` parameter to `EmployeesController.List()`:
  - When search is provided (2+ chars), filter by `FullName.Contains(search)` or `Email.Contains(search)` (case-insensitive)
  - Limit results to 20 when search is provided (for autocomplete performance)
  - When search is null/empty, return all (existing behavior)
- [x] Add `[FromQuery] string? search` parameter to `DepartmentsController.List()`:
  - Filter by `Name.Contains(search)` (case-insensitive)
  - Limit to 20 when searching
- [x] Add `[FromQuery] string? search` parameter to `GoalsController.List()` (via ListGoalsQuery):
  - Filter by `Title.Contains(search)` (case-insensitive)
  - Limit to 20 when searching
- [x] Update `DepartmentsController.GetById()` to include `ChildDepartments` navigation in the query and return them in the DTO
- [x] Update `GoalsController.GetById()` (via GetGoalQueryHandler) to include `ParentGoal` and `ChildGoals` navigations and return them in the DTO
- [x] Update `EmployeesController.GetById()` to include Goals with title/status (not just count) in the response
- [x] Update corresponding Application DTOs for the new fields (see Task 6)

**Acceptance criteria:**
- `GET /api/v1/employees?search=joh` returns employees matching "joh" in name or email
- `GET /api/v1/departments?search=fin` returns departments matching "fin"
- `GET /api/v1/goals?search=rev` returns goals matching "rev"
- Search results capped at 20 items
- Department detail returns ChildDepartments list
- Goal detail returns ParentGoal info and ChildGoals list
- Employee detail returns Goals list (not just count)
- All existing behavior preserved when search param is omitted

---

## Task 6: Model Updates
[^ toc](#table-of-contents)

**Purpose:** Update Application DTOs and Web Models to carry the new relationship data.

**Files:**
- MODIFY: `src/PMS.Application/Employees/DTOs/EmployeeDto.cs`
- MODIFY: `src/PMS.Application/Departments/DTOs/DepartmentDto.cs`
- MODIFY: `src/PMS.Application/Goals/DTOs/GoalDetailDto.cs`
- MODIFY: `src/PMS.Web/Models/EmployeeModels.cs`
- MODIFY: `src/PMS.Web/Models/DepartmentModels.cs`
- MODIFY: `src/PMS.Web/Models/GoalModels.cs`

**Steps:**

- [x] Update `EmployeeSummaryDto` (Application) to include `Title` (string?) -- needed for rich preview in EntitySelector dropdown
- [x] Update `EmployeeDetailDto` (Application) to include a `Goals` list (GoalSummaryDto: Id, Title, Status) instead of just GoalCount
  - Keep GoalCount as a computed property for backward compat if needed
- [x] Add `DepartmentSummaryDto` (Application): Id, Name, HeadName -- for RelatedCollection display
- [x] Update `DepartmentDetailDto` (Application) to include `ChildDepartments` (List<DepartmentSummaryDto>)
- [x] Update `GoalDetailDto` (Application) to include:
  - `ParentGoalId` (Guid?)
  - `ParentGoalTitle` (string?)
  - `ChildGoals` (List<GoalSummaryDto>: Id, Title, Status, EmployeeName)
- [x] Mirror all Application DTO changes in the corresponding Web Models:
  - `EmployeeSummaryModel` -- add `Title` (string?)
  - `EmployeeDetailModel` -- add `Goals` (List<GoalSummaryModel>)
  - Add `GoalSummaryModel` (Id, Title, Status)
  - `DepartmentDetailModel` -- add `ChildDepartments` (List<DepartmentSummaryModel>)
  - Add `DepartmentSummaryModel` (Id, Name, HeadName)
  - `GoalDetailDto` (Web) -- add `ParentGoalId`, `ParentGoalTitle`, `ChildGoals`

**Acceptance criteria:**
- All DTOs compile
- No breaking changes to existing API consumers (fields are additive)
- Web models match API response shapes

---

## Task 7: Refactor EmployeeDetail.razor
[^ toc](#table-of-contents)

**Purpose:** Apply .pms-form styling, replace ad-hoc relationship rendering with EntitySelector and RelatedCollection components.

**Files:**
- MODIFY: `src/PMS.Web/Pages/Employees/EmployeeDetail.razor`

**Steps:**

- [x] Wrap the form content in a `<div class="pms-form">` container (replacing the MudPaper)
- [x] Refactor "Personal Information" section:
  - Use `.field-grid` for the two-column layout
  - Use `.field-label` / `.field-value` classes instead of MudText Typo combinations
  - Keep Sage-synced indicator using `.sage-label` in edit mode
- [x] Refactor "Organisation" section -- replace Manager display with `EntitySelector<EmployeeSummaryModel>`:
  - **View mode (all users):** ReadOnly=true, shows clickable link to manager's employee page
  - **Edit mode (non-HR-Admin):** ReadOnly=true, SageLabel=true (shows "Synced from Sage" text)
  - **Edit mode (HR Admin):** ReadOnly=false, ShowOverrideWarning=true, SearchFunc calls `GET /api/v1/employees?search=...`
  - InitialDisplayText from `_employee.ManagerName`
  - NavigateUrl: `/employees/{id}`
- [x] Replace Department display with `EntitySelector<DepartmentSummaryModel>`:
  - Same Sage-owned logic as Manager
  - SearchFunc calls `GET /api/v1/departments?search=...`
  - NavigateUrl: `/departments/{id}`
- [x] Refactor "System Settings" section using `.field-grid` layout
- [x] Replace Direct Reports section with `RelatedCollection<EmployeeSummaryModel>`:
  - Label: "Direct Reports"
  - DisplayFunc: `e => e.FullName`
  - DetailFunc: `e => e.Title ?? ""`
  - NavigateUrl: `/employees/{e.Id}`
- [x] Replace Goals section with `RelatedCollection<GoalSummaryModel>`:
  - Label: "Goals"
  - DisplayFunc: `g => g.Title`
  - DetailFunc: `g => g.Status`
  - NavigateUrl: `/goals/{g.Id}`
- [x] Add HR Admin detection logic:
  - Parse the user's role from the JWT token (similar to how GoalDetail gets employeeId)
  - Check if role includes HRAdmin flag
  - Pass IsHRAdmin to determine EntitySelector mode for Sage-owned fields
- [x] Update Save() to include ManagerId and DepartmentId when HR Admin changes them
- [x] Ensure `Embedded` mode still works (view-only, no sticky header, no breadcrumbs)

**Acceptance criteria:**
- Form uses `.pms-form` styling throughout
- Manager/Department fields use EntitySelector with correct Sage behavior per role
- Direct Reports and Goals use RelatedCollection with expand/collapse
- Embedded mode renders correctly (view-only, compact)
- Save persists HR Admin overrides to Manager/Department
- Non-HR-Admin users cannot edit Sage-owned fields

---

## Task 8: Refactor DepartmentDetail.razor
[^ toc](#table-of-contents)

**Purpose:** Apply .pms-form styling, replace MudSelect dropdown with EntitySelector, add missing RelatedCollections.

**Files:**
- MODIFY: `src/PMS.Web/Pages/Departments/DepartmentDetail.razor`

**Steps:**

- [x] Wrap the form content in a `<div class="pms-form">` container
- [x] Refactor "Department Information" section using `.field-grid` / `.field-label` / `.field-value`
- [x] Replace Department Head MudSelect with `EntitySelector<EmployeeSummaryModel>`:
  - **View mode:** clickable link to employee page
  - **Edit mode:** full EntitySelector with server-side search across all employees (not just dept employees)
  - SearchFunc calls `GET /api/v1/employees?search=...`
  - NavigateUrl: `/employees/{id}`
  - This is NOT Sage-owned -- no override warning needed
- [x] Replace ParentDepartment display with `EntitySelector<DepartmentSummaryModel>`:
  - **View mode:** clickable link to parent department page
  - **Edit mode (non-HR-Admin):** ReadOnly=true, SageLabel=true
  - **Edit mode (HR Admin):** ReadOnly=false, ShowOverrideWarning=true (future -- for now just read-only with Sage label since ParentDepartmentId is Sage-owned)
  - NavigateUrl: `/departments/{id}`
- [x] Replace Employees list with `RelatedCollection<EmployeeSummaryModel>`:
  - Label: "Employees"
  - DisplayFunc: `e => e.FullName`
  - DetailFunc: `e => e.Title ?? ""`
  - NavigateUrl: `/employees/{e.Id}`
- [x] Add NEW `RelatedCollection<DepartmentSummaryModel>` for Child Departments:
  - Label: "Child Departments"
  - DisplayFunc: `d => d.Name`
  - DetailFunc: `d => d.HeadName ?? ""`
  - NavigateUrl: `/departments/{d.Id}`
- [x] Update Save() to include HeadId from EntitySelector (replaces current `_editHeadId`)
- [x] Ensure `Embedded` mode still works

**Acceptance criteria:**
- Form uses `.pms-form` styling
- Department Head uses EntitySelector with server-side search (no more loading all employees into MudSelect)
- Parent Department shown as EntitySelector (read-only with Sage label for now)
- Employees and Child Departments both use RelatedCollection
- Embedded mode works correctly
- Save persists Head selection

---

## Task 9: Refactor GoalDetail.razor
[^ toc](#table-of-contents)

**Purpose:** Apply .pms-form styling, use EntitySelector for Employee/ParentGoal, replace bespoke KeyResults form with InlineChildEditor, add ChildGoals RelatedCollection.

**Files:**
- MODIFY: `src/PMS.Web/Pages/Goals/GoalDetail.razor`

**Steps:**

- [x] Wrap the form content in a `<div class="pms-form">` container
- [x] Refactor status/progress/weight row using `.field-grid`
- [x] Replace Employee display (currently not shown!) with `EntitySelector<EmployeeSummaryModel>`:
  - **Always ReadOnly** -- employee assignment is immutable after goal creation
  - Shows clickable link to the employee page in view mode
  - In New mode: use the current JWT-based employee ID auto-selection, but show it as a read-only display (employee cannot be changed)
  - NavigateUrl: `/employees/{id}`
  - InitialDisplayText from `_goal.EmployeeName`
- [x] Add NEW `EntitySelector<GoalDto>` for Parent Goal:
  - **View mode:** clickable link to parent goal (or "--" if none)
  - **Edit mode (Draft):** editable EntitySelector -- search goals by title
  - **Edit mode (Active/Completed/Cancelled):** ReadOnly (parent cannot change after Draft)
  - SearchFunc calls `GET /api/v1/goals?search=...&employeeId=...` (search within same employee's goals, exclude self)
  - NavigateUrl: `/goals/{id}`
  - DisplayFunc: `g => g.Title`
  - DetailFunc: `g => $"{g.Status} - {g.EmployeeName}"`
- [x] Refactor Goal Definition fields using `.field-grid` / `.field-label` / `.field-value`
- [x] Replace bespoke Key Results inline form with `InlineChildEditor<EditableKeyResult>`:
  - Columns:
    - Title (Text, "2fr")
    - Unit (Select, "120px", options: Percentage/Number/Currency/Boolean)
    - Target Value (Decimal, "100px") -- conditionally shown based on Unit (hidden for Boolean)
    - Current Value (Decimal, "100px") -- shown only for existing goals, not New mode
    - Progress (read-only text, "80px") -- show ProgressPercentage with bar
  - ReadOnly: determined by CanEditKeyResultDefinition for definition columns, CanEditProgress for current value
  - OnAdd: returns new EditableKeyResult with defaults
  - AddLabel: "Add Key Result"
  - **Note:** The Key Results editor has special behavior -- definition columns (Title, Unit, Target) are only editable in Draft, while progress columns (CurrentValue) are editable in Draft+Active. This may require splitting into definition columns (ReadOnly when !CanEditKeyResultDefinition) and progress columns (ReadOnly when !CanEditProgress), OR making ReadOnly per-column rather than per-component. **Decision: Add an optional `IsReadOnly` func to ColumnDefinition<TItem> that overrides the component-level ReadOnly for that column.**
- [x] Add NEW `RelatedCollection<GoalSummaryModel>` for Child Goals:
  - Label: "Child Goals"
  - DisplayFunc: `g => g.Title`
  - DetailFunc: `g => g.Status`
  - NavigateUrl: `/goals/{g.Id}`
- [x] Move RelatedCollections (Child Goals) to the bottom of the form, after all editable fields
- [x] Preserve all status-dependent editability rules:
  - Draft: full edit (title, description, type, due date, key result definitions, parent goal)
  - Active: progress only (current values, due date, status)
  - Completed/Cancelled: fully locked (view only)
- [x] Update Save() to include ParentGoalId when changed
- [x] Manual progress slider: keep existing behavior when no key results

**Acceptance criteria:**
- Form uses `.pms-form` styling
- Employee shown as immutable EntitySelector with clickable link
- Parent Goal shown as EntitySelector (editable in Draft only)
- Key Results use InlineChildEditor with correct column-level editability
- Child Goals shown as RelatedCollection
- Status-dependent edit rules preserved exactly
- New goal creation still works
- Goal deletion still works

---

## Task 10: Integration Testing
[^ toc](#table-of-contents)

**Purpose:** Verify everything compiles and works together.

**Steps:**

- [x] Run `dotnet build` on the full solution -- fix any compilation errors
- [x] Run `dotnet test` -- ensure all 48 existing tests still pass
- [x] Manual verification checklist:
  - [x] Employee detail: view mode shows Manager/Department as clickable links
  - [x] Employee detail: edit mode (non-HR-Admin) shows Sage fields as read-only with "Synced from Sage"
  - [x] Employee detail: Direct Reports and Goals sections expand/collapse correctly
  - [x] Department detail: Head field uses EntitySelector with search
  - [x] Department detail: Employees and Child Departments sections expand/collapse
  - [x] Goal detail (Draft): all fields editable, Parent Goal selector works
  - [x] Goal detail (Active): definition locked, progress editable
  - [x] Goal detail (view): all EntitySelectors show clickable links
  - [x] New goal: creates successfully with key results
  - [x] Embedded mode: Employee and Department detail render in organogram panel
  - [x] InlineChildEditor: add row, delete row, edit cell values all work

---

## Dependency Graph
[^ toc](#table-of-contents)

```
Task 1 (CSS)
  |
  +--- Task 2 (EntitySelector)
  |      |
  +--- Task 3 (RelatedCollection)
  |      |
  +--- Task 4 (InlineChildEditor)
  |      |
  +--- Task 5 (API Search) --- Task 6 (Model Updates)
         |                        |
         +------------------------+
         |
         +--- Task 7 (Employee refactor)
         +--- Task 8 (Department refactor)
         +--- Task 9 (Goal refactor)
               |
               +--- Task 10 (Integration testing)
```

- Task 1 must be done first (all others depend on CSS classes)
- Tasks 2, 3, 4 can be done in parallel (independent components)
- Tasks 5 and 6 can be done in parallel with 2-4 (API and model changes)
- Tasks 7, 8, 9 require Tasks 1-6 to be complete
- Tasks 7, 8, 9 can be done in parallel with each other
- Task 10 requires all previous tasks

---

## Key Design Decisions
[^ toc](#table-of-contents)

1. **Per-column ReadOnly on InlineChildEditor:** Added optional `IsReadOnly` func on ColumnDefinition to support Goal's split editability (definition locked in Active, progress still editable). This avoids needing two separate InlineChildEditor instances for the same table.

2. **Search via existing list endpoints:** Rather than creating separate `/search` endpoints, the existing list endpoints get a `?search=` query parameter. This keeps the API surface small and leverages existing controller logic.

3. **InitialDisplayText on EntitySelector:** Avoids a separate API call to resolve the display text when the parent DTO already has it (e.g., `_employee.ManagerName`). The component only needs to call SearchFunc when the user starts typing.

4. **HR Admin detection in Blazor:** Parse the role claim from the JWT token on the client side. The UserRole flags enum already exists in `PMS.Web.Models`. This determines whether Sage-owned fields render as EntitySelector (editable) or plain text (read-only).

5. **UpdateEmployeeCommand expansion:** Currently only updates PMS-owned fields (Role, PhoneNumber, PreferredChannel). For HR Admin Sage overrides, add optional ManagerId and DepartmentId fields to the command. The API handler checks the caller's role before allowing Sage field updates.
