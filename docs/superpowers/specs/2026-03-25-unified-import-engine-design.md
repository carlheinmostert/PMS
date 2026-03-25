# Unified Import Engine -- Design Spec

## Version History
[^ toc](#table-of-contents)

| Version | Date | Summary |
|---------|------|---------|
| 1.0 | 2026-03-25 | Initial spec: unified ImportEngine merging Sage sync and bulk edit into single spreadsheet format, FK resolution by human-readable identifiers, preview/execute workflow, export support |

## Table of Contents

- [Version History](#version-history)
- [Overview](#overview)
- [Goals](#goals)
- [Non-Goals](#non-goals)
- [Spreadsheet Format](#spreadsheet-format)
  - [Employees Sheet](#employees-sheet)
  - [Departments Sheet](#departments-sheet)
- [Record Matching Logic](#record-matching-logic)
  - [Employee Matching](#employee-matching)
  - [Department Matching](#department-matching)
- [FK Resolution Rules](#fk-resolution-rules)
  - [Employee FK Fields](#employee-fk-fields)
  - [Department FK Fields](#department-fk-fields)
  - [Resolution Scope](#resolution-scope)
  - [Blank vs Missing](#blank-vs-missing)
- [Processing Order](#processing-order)
- [Deactivation](#deactivation)
- [Error Handling](#error-handling)
  - [Error Types](#error-types)
  - [Error Behaviour](#error-behaviour)
- [Preview vs Execution](#preview-vs-execution)
  - [Preview Response](#preview-response)
  - [Execution](#execution)
- [Export Format](#export-format)
- [Architecture](#architecture)
  - [Interfaces and Services](#interfaces-and-services)
  - [Replaced Components](#replaced-components)
- [Backwards Compatibility](#backwards-compatibility)

## Overview
[^ toc](#table-of-contents)

The current system has two separate engines for spreadsheet-based data operations:

- **SyncEngine** -- imports employee and department data from Sage HR exports, matching by SageEmployeeId/SageDepartmentId, with field ownership rules that lock Sage-owned fields from editing.
- **BulkEditEngine** -- exports PMS data to a spreadsheet, allows editing of PMS-owned fields only (Role, PhoneNumber, PreferredChannel), and re-imports the changes by matching on internal Id.

This split creates unnecessary complexity. The two engines share most of their logic (Excel parsing, record matching, preview generation, error reporting) but differ only in which columns are present and how records are matched.

The Unified Import Engine merges both into a single ImportEngine with one spreadsheet format. All fields are present and editable. FK resolution uses human-readable identifiers -- email addresses for employees, names for departments -- instead of opaque GUIDs or Sage IDs. The engine auto-detects whether each row is a create or update based on the presence of identity columns (SageEmployeeId, Id).

## Goals
[^ toc](#table-of-contents)

- Single spreadsheet format for all import operations (Sage sync, bulk edit, initial data load)
- All fields editable in one place -- no more "Sage-owned" vs "PMS-owned" distinction at the import level
- Human-readable FK resolution (email for employees, name for departments) so spreadsheets are usable without looking up GUIDs
- Non-destructive by default: missing rows do not deactivate anyone, partial uploads are safe
- Preview before execution: full change list with error reporting before any data is written
- Export produces a round-trippable spreadsheet that can be edited and re-imported

## Non-Goals
[^ toc](#table-of-contents)

- Real-time Sage API integration (remains in the roadmap parking lot)
- Importing entities beyond Employee and Department (Goals, Reviews, etc. are managed in-app)
- Conflict resolution for concurrent imports (single-user admin operation)
- Undo/rollback after execution (audit log provides history, but no automatic rollback)

## Spreadsheet Format
[^ toc](#table-of-contents)

The import spreadsheet is an Excel workbook (.xlsx) with two sheets. Both sheets are optional -- an import file may contain only Employees, only Departments, or both.

### Employees Sheet
[^ toc](#table-of-contents)

| Column | Type | Notes |
|--------|------|-------|
| SageEmployeeId | string? | Sage record identity (optional) |
| Id | Guid? | PMS record identity (optional) |
| FirstName | string | Required for new records |
| LastName | string | Required for new records |
| Email | string | Required for new records |
| Title | string? | Job title |
| JobLevel | string? | |
| HireDate | string? | Multi-format date parsing (see below) |
| DepartmentName | string? | Resolved by exact department name match |
| ManagerEmail | string? | Resolved by exact employee email match |
| Role | string? | Flags enum: "Employee", "Employee, Manager" |
| PhoneNumber | string? | |
| PreferredChannel | string? | "Web" or "WhatsApp" |
| Status | string? | "Active" or "Inactive". Blank = no change |

**HireDate parsing:** The engine accepts multiple date formats to accommodate different regional settings in Excel exports: `yyyy-MM-dd`, `dd/MM/yyyy`, `MM/dd/yyyy`, `d MMMM yyyy`, and ISO 8601. The parser tries each format in order and uses the first successful parse.

### Departments Sheet
[^ toc](#table-of-contents)

| Column | Type | Notes |
|--------|------|-------|
| SageDepartmentId | string? | Sage record identity (optional) |
| Id | Guid? | PMS record identity (optional) |
| Name | string | Required. Used for resolution by other rows |
| ParentDepartmentName | string? | Resolved by exact department name match |
| HeadEmail | string? | Resolved by exact employee email match |

## Record Matching Logic
[^ toc](#table-of-contents)

Each row is classified as a create or update based on which identity columns are populated.

### Employee Matching
[^ toc](#table-of-contents)

| SageEmployeeId | Id | Action |
|----------------|-----|--------|
| present | blank | Match by SageEmployeeId. Update existing record. |
| blank | present | Match by Id (GUID). Update existing record. |
| present | present | Match by Id. Update SageEmployeeId on the matched record. |
| blank | blank | Create new record. Required fields must be present. |

### Department Matching
[^ toc](#table-of-contents)

| SageDepartmentId | Id | Action |
|------------------|-----|--------|
| present | blank | Match by SageDepartmentId. Update existing record. |
| blank | present | Match by Id (GUID). Update existing record. |
| present | present | Match by Id. Update SageDepartmentId on the matched record. |
| blank | blank | Create new record. Name is required. |

If a match-by-identity column finds no existing record, the row is treated as an error (not silently created). This prevents typos in SageEmployeeId or Id from creating duplicate records.

## FK Resolution Rules
[^ toc](#table-of-contents)

All foreign key columns use human-readable identifiers instead of GUIDs.

### Employee FK Fields
[^ toc](#table-of-contents)

- **ManagerEmail** -- resolved by exact match on Employee.Email. Email is guaranteed unique in the system.
- **HeadEmail** -- resolved by exact match on Employee.Email. Same guarantee.

### Department FK Fields
[^ toc](#table-of-contents)

- **DepartmentName** -- resolved by exact match on Department.Name. If multiple departments share the same name, this is an error (ambiguous resolution).
- **ParentDepartmentName** -- resolved by exact match on Department.Name. Same ambiguity rule.

### Resolution Scope
[^ toc](#table-of-contents)

FK resolution happens against the current database state PLUS new records created by the same import. Since departments are processed first (see [Processing Order](#processing-order)), a new department created in the Departments sheet is available for resolution when processing the Employees sheet.

Within the Departments sheet, ParentDepartmentName can reference another department being created in the same import. The engine processes department rows in dependency order (parents before children) to support this.

### Blank vs Missing
[^ toc](#table-of-contents)

There is an important distinction between a blank cell and a missing column:

- **Blank/empty value** in a present column = clear the relationship (set FK to null). This is an explicit "remove this relationship" signal.
- **Missing column entirely** = field not provided, no change to existing value. This supports partial imports where only some columns are included.

For new records, a missing column and a blank cell are equivalent -- both result in null.

## Processing Order
[^ toc](#table-of-contents)

The engine processes the spreadsheet in three phases:

1. **Departments first** -- create and update department records, resolving ParentDepartmentName within the department set. Dependency ordering ensures parent departments are created before children that reference them.
2. **Employees second** -- create and update employee records, resolving DepartmentName (against DB + newly created departments) and ManagerEmail (against DB + newly created employees from earlier rows).
3. **Deactivation last** -- process any rows with Status="Inactive" by calling SoftDelete() on the matched entity. This runs after all creates and updates so that FK resolution is not affected by deactivated records.

## Deactivation
[^ toc](#table-of-contents)

Deactivation is explicit only. The Status column controls whether a record is active or inactive:

| Status value | Effect |
|-------------|--------|
| "Active" | Ensure the record is active. If previously soft-deleted, reactivate it. |
| "Inactive" | Soft-delete the record via BaseEntity.SoftDelete() (sets IsDeleted=true, DeletedAt=now). |
| blank/empty | No change to the record's current active/inactive state. |

**No auto-deactivation from missing rows.** If a spreadsheet contains 50 employees but the database has 100, the 50 missing employees are left untouched. This makes partial uploads safe -- you can import a single department's employees without affecting anyone else.

## Error Handling
[^ toc](#table-of-contents)

### Error Types
[^ toc](#table-of-contents)

| Error | Trigger | Example |
|-------|---------|---------|
| Ambiguous department name | Multiple departments share the name used in DepartmentName or ParentDepartmentName | DepartmentName="Operations" but two departments are named "Operations" |
| Unknown email | No employee found with the email used in ManagerEmail or HeadEmail | ManagerEmail="nobody@company.com" |
| Unknown department name | No department found with the name used in DepartmentName or ParentDepartmentName | DepartmentName="Fake Dept" |
| Missing required fields | New record (no Id or SageId) missing FirstName, LastName, or Email (employees) or Name (departments) | Row with blank FirstName and no Id |
| Invalid GUID | Id column contains a value that is not a valid GUID | Id="not-a-guid" |
| Invalid enum value | Role, PreferredChannel, or Status column contains an unrecognised value | Role="SuperAdmin" |
| Unmatched identity | SageEmployeeId or Id provided but no existing record found | SageEmployeeId="SAG999" with no match |
| Circular department hierarchy | ParentDepartmentName creates a cycle in the department tree | Dept A -> Dept B -> Dept A |

### Error Behaviour
[^ toc](#table-of-contents)

Errors are **non-blocking**: rows with errors are skipped, and all other valid rows still process. Each error row appears in the preview response with the specific error message, allowing the user to fix the spreadsheet and re-import.

Errors are reported per-row and per-field. A single row can have multiple errors (e.g., invalid Role AND unknown ManagerEmail).

## Preview vs Execution
[^ toc](#table-of-contents)

The import follows a two-step workflow: preview first, then execute.

### Preview Response
[^ toc](#table-of-contents)

The preview endpoint parses the spreadsheet, runs all matching and FK resolution logic, and returns a full change list without writing anything to the database. The response includes:

**Per-entity summary:**
- **Created** -- new records that will be inserted (with all resolved field values)
- **Updated** -- existing records with field-level change tracking (old value -> new value)
- **Unchanged** -- matched records where no fields differ
- **Error** -- rows that cannot be processed, with specific error messages

**Change detail for updates:**
- Field-level diffs: which fields changed, old value, new value
- Manager change tracking: "Manager: Jane Smith -> John Doe"
- Department change tracking: "Department: Sales -> Marketing"
- Department hierarchy changes: "Parent: null -> Corporate"

### Execution
[^ toc](#table-of-contents)

The execution endpoint accepts the same spreadsheet file (or a reference to the previewed import) and applies all changes to the database. Execution only happens after the user reviews the preview and explicitly confirms.

The execution response mirrors the preview format, confirming what was actually applied.

## Export Format
[^ toc](#table-of-contents)

The export endpoint generates an Excel workbook (.xlsx) with both sheets populated from the current database state. This produces a round-trippable file: export, edit, re-import.

**Employees sheet export:**
- All columns from the [Employees Sheet](#employees-sheet) format are included
- DepartmentName is pre-filled by resolving Employee.DepartmentId to Department.Name
- ManagerEmail is pre-filled by resolving Employee.ManagerId to the manager's Email
- SageEmployeeId is included if present (null if not Sage-linked)
- Id is always populated
- Status is always populated ("Active" or "Inactive")

**Departments sheet export:**
- All columns from the [Departments Sheet](#departments-sheet) format are included
- ParentDepartmentName is pre-filled by resolving Department.ParentDepartmentId to the parent's Name
- HeadEmail is pre-filled by resolving Department.HeadEmployeeId to the head's Email
- SageDepartmentId is included if present
- Id is always populated

The export includes all records (both active and inactive) so the full dataset is available for review. Inactive records have Status="Inactive".

## Architecture
[^ toc](#table-of-contents)

### Interfaces and Services
[^ toc](#table-of-contents)

The engine follows Clean Architecture. Interfaces live in the Application layer; implementations that depend on external libraries (ClosedXML) live in Infrastructure.

| Component | Layer | Responsibility |
|-----------|-------|----------------|
| IImportDataProvider | Application | Interface for reading import data from a spreadsheet. Returns typed row collections. |
| ExcelImportProvider | Infrastructure | ClosedXML-based implementation of IImportDataProvider. Handles .xlsx parsing, column detection, type conversion. |
| ImportEngine | Application | Core processing logic. Record matching, FK resolution, change detection, error collection. No dependency on file format. |
| ImportPreviewService | Application | Orchestrates preview workflow: calls IImportDataProvider to parse, then ImportEngine to process, returns preview result. |
| ImportExportService | Application | Generates export data (typed row collections). Infrastructure layer renders to Excel. |
| IImportExportRenderer | Application | Interface for rendering export data to a file format. |
| ExcelExportRenderer | Infrastructure | ClosedXML-based implementation. Renders export data to .xlsx. |

### Replaced Components
[^ toc](#table-of-contents)

The following existing components are replaced by the unified engine:

| Old Component | Replaced By |
|---------------|-------------|
| ISyncDataProvider | IImportDataProvider |
| IBulkEditDataProvider | IImportDataProvider |
| ExcelSyncProvider | ExcelImportProvider |
| ExcelBulkEditProvider | ExcelImportProvider |
| SyncEngine | ImportEngine |
| BulkEditEngine | ImportEngine |
| SyncPreviewService | ImportPreviewService |
| BulkEditPreviewService | ImportPreviewService |

The old components should be removed after the unified engine is fully operational.

## Backwards Compatibility
[^ toc](#table-of-contents)

**Old bulk edit files work.** A spreadsheet with only Id + Role/PhoneNumber/PreferredChannel columns (the old bulk edit format) imports correctly. Missing columns are treated as "no change" per the [Blank vs Missing](#blank-vs-missing) rule. The Id column triggers match-by-GUID, and only the provided columns are updated.

**Old Sage sync files do NOT work.** The previous Sage import format used SageManagerId (a Sage ID for the manager) and SageDepartmentId as an FK (rather than DepartmentName). These columns are not recognised by the new engine. This is acceptable because no live Sage system is connected -- the Sage import was designed speculatively for a future integration that has not materialised. When Sage integration does happen, the export from Sage will be mapped to the new format.
