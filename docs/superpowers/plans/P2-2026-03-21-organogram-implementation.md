# Organogram Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build an interactive organogram (org chart) that visualises department hierarchy and employee reporting structure in one combined view with semantic zoom, search, context menus, and HR Admin drag-and-drop management.

**Architecture:** d3-org-chart v3 loaded via CDN, wrapped in a Blazor WASM component using IJSRuntime interop. A new API endpoint returns a flat node list (employees + departments) which d3-org-chart assembles into a tree client-side. Role-based filtering is server-side.

**Tech Stack:** d3 v7, d3-org-chart v3, Blazor WASM, MudBlazor v9, ASP.NET Core Web API, EF Core, PostgreSQL

**Spec:** `docs/superpowers/specs/S2-2026-03-21-organogram-design.md`

---

## Table of Contents

- [File Structure](#file-structure)
  - [New Files](#new-files)
  - [Modified Files](#modified-files)
- [Task 1: Organogram DTO and Query Handler](#task-1-organogram-dto-and-query-handler)
- [Task 2: API Endpoint](#task-2-api-endpoint)
- [Task 3: JS Interop Layer](#task-3-js-interop-layer)
- [Task 4: Blazor Client Models](#task-4-blazor-client-models)
- [Task 5: PmsOrganogram Wrapper Component](#task-5-pmsorganogram-wrapper-component)
- [Task 6: Organogram Page](#task-6-organogram-page)
- [Task 7: Navigation Integration](#task-7-navigation-integration)
- [Task 8: My Team Dashboard Widget](#task-8-my-team-dashboard-widget)
- [Task 9: Integration Testing](#task-9-integration-testing)
- [Task 10: d3-flextree Dependency and Unified Tree](#task-10-d3-flextree-dependency-and-unified-tree)
- [Task 11: Focus Drill-Down with Accumulating Breadcrumbs](#task-11-focus-drill-down-with-accumulating-breadcrumbs)
- [Task 12: Collapsible Detail Panel with Embedded Entity Forms](#task-12-collapsible-detail-panel-with-embedded-entity-forms)
- [Task 13: Node Icons, Selection Highlight, and Floating Action Buttons](#task-13-node-icons-selection-highlight-and-floating-action-buttons)
- [Task 14: In-Place Editing via Embedded Parameter](#task-14-in-place-editing-via-embedded-parameter)
- [Task 15: Colour Palette Customisation](#task-15-colour-palette-customisation)
- [Task 16: Employee Directory Grid Enhancements](#task-16-employee-directory-grid-enhancements)
- [Task 17: Excel-Style Column Filters and Organogram Highlight Navigation](#task-17-excel-style-column-filters-and-organogram-highlight-navigation)
- [Task 18: Safari Compatibility Fixes](#task-18-safari-compatibility-fixes)
- [Task 19: SVG Hover Action Icons](#task-19-svg-hover-action-icons)
- [Summary](#summary)


## File Structure
[^ toc](#table-of-contents)

### New Files
[^ toc](#table-of-contents)

```
src/PMS.Application/Organogram/
  OrganogramNodeDto.cs                <- Flat node DTO (employee + department node types)
  GetOrganogramQuery.cs               <- Query + handler with role-based filtering

src/PMS.Api/Controllers/
  OrganogramController.cs             <- GET /api/v1/organogram endpoint

src/PMS.Web/Pages/Organogram/
  Organogram.razor                    <- Page: search bar, breadcrumbs, chart component, context menu

src/PMS.Web/Components/
  PmsOrganogram.razor                 <- Reusable Blazor wrapper for d3-org-chart

src/PMS.Web/wwwroot/js/
  organogram-interop.js               <- JS interop: d3-org-chart init, events, cleanup

src/PMS.Web/Models/
  OrganogramModels.cs                 <- Client-side models for Blazor

tests/PMS.Application.Tests/Organogram/
  GetOrganogramQueryHandlerTests.cs   <- Unit tests for query handler
```

### Modified Files
[^ toc](#table-of-contents)

```
src/PMS.Web/wwwroot/index.html                    <- Add d3 + d3-org-chart CDN scripts (in body)
src/PMS.Web/Layout/NavMenu.razor                   <- Add Organogram nav link
src/PMS.Web/Pages/Dashboard.razor                  <- Add "My Team" widget
src/PMS.Infrastructure/DependencyInjection.cs      <- Register GetOrganogramQueryHandler
```

---

## Task 1: Organogram DTO and Query Handler
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Application/Organogram/OrganogramNodeDto.cs`
- Create: `src/PMS.Application/Organogram/GetOrganogramQuery.cs`
- Create: `tests/PMS.Application.Tests/Organogram/GetOrganogramQueryHandlerTests.cs`
- Modify: `src/PMS.Infrastructure/DependencyInjection.cs`

- [x] **Step 1: Create the OrganogramNodeDto**

```csharp
// src/PMS.Application/Organogram/OrganogramNodeDto.cs
namespace PMS.Application.Organogram;

public record OrganogramNodeDto(
    Guid Id,
    Guid? ParentId,
    string Name,
    string? Title,
    Guid? DepartmentId,
    string? DepartmentName,
    int DirectReportsCount,
    bool IsDepartmentHead,
    string NodeType,        // "employee" or "department"
    int? EmployeeCount,     // department nodes only
    int? ChildDepartmentCount // department nodes only
);
```

- [x] **Step 2: Write failing test for GetOrganogramQueryHandler**

```csharp
// tests/PMS.Application.Tests/Organogram/GetOrganogramQueryHandlerTests.cs
using PMS.Application.Organogram;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;
using NSubstitute;

namespace PMS.Application.Tests.Organogram;

public class GetOrganogramQueryHandlerTests
{
    private readonly IRepository<Employee> _employeeRepo = Substitute.For<IRepository<Employee>>();
    private readonly IRepository<Department> _departmentRepo = Substitute.For<IRepository<Department>>();
    private readonly GetOrganogramQueryHandler _handler;

    public GetOrganogramQueryHandlerTests()
    {
        _handler = new GetOrganogramQueryHandler(_employeeRepo, _departmentRepo);
    }

    [Fact]
    public async Task Handle_ReturnsEmployeeAndDepartmentNodes()
    {
        // Arrange
        var deptId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();

        var dept = new Department { Id = deptId, Name = "Engineering" };
        var manager = new Employee
        {
            Id = managerId, FirstName = "Sarah", LastName = "Chen",
            Title = "Director", DepartmentId = deptId, Role = Role.DeptHead
        };
        dept.HeadId = managerId;
        var employee = new Employee
        {
            Id = employeeId, FirstName = "James", LastName = "Nkosi",
            Title = "Developer", DepartmentId = deptId, ManagerId = managerId,
            Role = Role.Employee
        };

        _departmentRepo.FindAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Department, bool>>>(),
            Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Department, object>>[]>())
            .Returns(new List<Department> { dept });

        _employeeRepo.FindAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Employee, bool>>>(),
            Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Employee, object>>[]>())
            .Returns(new List<Employee> { manager, employee });

        var query = new GetOrganogramQuery(null, null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.Count >= 3); // 1 dept + 2 employees
        Assert.Contains(result, n => n.NodeType == "department" && n.Name == "Engineering");
        Assert.Contains(result, n => n.NodeType == "employee" && n.Name == "Sarah Chen");
        Assert.Contains(result, n => n.NodeType == "employee" && n.Name == "James Nkosi" && n.ParentId == managerId);
    }

    [Fact]
    public async Task Handle_SetsIsDepartmentHead_WhenEmployeeIsHead()
    {
        var deptId = Guid.NewGuid();
        var headId = Guid.NewGuid();

        var dept = new Department { Id = deptId, Name = "HR", HeadId = headId };
        var head = new Employee
        {
            Id = headId, FirstName = "Thandi", LastName = "Moyo",
            Title = "HR Director", DepartmentId = deptId, Role = Role.DeptHead
        };

        _departmentRepo.FindAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Department, bool>>>(),
            Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Department, object>>[]>())
            .Returns(new List<Department> { dept });

        _employeeRepo.FindAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Employee, bool>>>(),
            Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Employee, object>>[]>())
            .Returns(new List<Employee> { head });

        var result = await _handler.Handle(new GetOrganogramQuery(null, null), CancellationToken.None);

        var headNode = result.First(n => n.NodeType == "employee" && n.Name == "Thandi Moyo");
        Assert.True(headNode.IsDepartmentHead);
    }
}
```

- [x] **Step 3: Run tests to verify they fail**

Run: `dotnet test tests/PMS.Application.Tests/ --filter "FullyQualifiedName~Organogram" -v minimal`
Expected: FAIL -- GetOrganogramQueryHandler does not exist

- [x] **Step 4: Implement GetOrganogramQuery and Handler**

```csharp
// src/PMS.Application/Organogram/GetOrganogramQuery.cs
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Organogram;

public record GetOrganogramQuery(Guid? ForEmployeeId, Guid? ForDepartmentId);

public class GetOrganogramQueryHandler
{
    private readonly IRepository<Employee> _employeeRepo;
    private readonly IRepository<Department> _departmentRepo;

    public GetOrganogramQueryHandler(
        IRepository<Employee> employeeRepo,
        IRepository<Department> departmentRepo)
    {
        _employeeRepo = employeeRepo;
        _departmentRepo = departmentRepo;
    }

    public async Task<IReadOnlyList<OrganogramNodeDto>> Handle(
        GetOrganogramQuery query, CancellationToken ct)
    {
        var departments = await _departmentRepo.FindAsync(
            d => true, ct,
            d => d.Head!,
            d => d.Employees,
            d => d.ParentDepartment!);

        var employees = await _employeeRepo.FindAsync(
            e => e.Status == EmployeeStatus.Active, ct,
            e => e.Department!,
            e => e.DirectReports);

        var headIds = departments
            .Where(d => d.HeadId.HasValue)
            .Select(d => d.HeadId!.Value)
            .ToHashSet();

        var nodes = new List<OrganogramNodeDto>();

        // Department nodes (recursive headcount includes sub-departments)
        foreach (var dept in departments)
        {
            var descendantDeptIds = GetDepartmentAndDescendants(dept.Id, departments);
            var recursiveHeadcount = employees.Count(e => e.DepartmentId.HasValue && descendantDeptIds.Contains(e.DepartmentId.Value));

            nodes.Add(new OrganogramNodeDto(
                Id: dept.Id,
                ParentId: dept.ParentDepartmentId,
                Name: dept.Name,
                Title: dept.Head?.FullName,
                DepartmentId: dept.Id,
                DepartmentName: dept.Name,
                DirectReportsCount: 0,
                IsDepartmentHead: false,
                NodeType: "department",
                EmployeeCount: recursiveHeadcount,
                ChildDepartmentCount: departments.Count(d => d.ParentDepartmentId == dept.Id)
            ));
        }

        // Employee nodes
        foreach (var emp in employees)
        {
            nodes.Add(new OrganogramNodeDto(
                Id: emp.Id,
                ParentId: emp.ManagerId,
                Name: emp.FullName,
                Title: emp.Title,
                DepartmentId: emp.DepartmentId,
                DepartmentName: emp.Department?.Name,
                DirectReportsCount: emp.DirectReports.Count,
                IsDepartmentHead: headIds.Contains(emp.Id),
                NodeType: "employee",
                EmployeeCount: null,
                ChildDepartmentCount: null
            ));
        }

        // Scope filtering for regular employees
        if (query.ForEmployeeId.HasValue)
        {
            var emp = employees.FirstOrDefault(e => e.Id == query.ForEmployeeId.Value);
            if (emp != null && emp.DepartmentId.HasValue)
            {
                var deptIds = GetDepartmentAndDescendants(emp.DepartmentId.Value, departments);
                var ancestorDeptIds = GetAncestorDepartments(emp.DepartmentId.Value, departments);
                var allowedDeptIds = deptIds.Union(ancestorDeptIds).ToHashSet();

                nodes = nodes.Where(n =>
                    (n.NodeType == "department" && allowedDeptIds.Contains(n.Id)) ||
                    (n.NodeType == "employee" && n.DepartmentId.HasValue && deptIds.Contains(n.DepartmentId.Value))
                ).ToList();
            }
        }

        return nodes.AsReadOnly();
    }

    private static HashSet<Guid> GetDepartmentAndDescendants(Guid deptId, IReadOnlyList<Department> allDepts)
    {
        var result = new HashSet<Guid> { deptId };
        var queue = new Queue<Guid>();
        queue.Enqueue(deptId);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var child in allDepts.Where(d => d.ParentDepartmentId == current))
            {
                if (result.Add(child.Id))
                    queue.Enqueue(child.Id);
            }
        }
        return result;
    }

    private static HashSet<Guid> GetAncestorDepartments(Guid deptId, IReadOnlyList<Department> allDepts)
    {
        var result = new HashSet<Guid>();
        var current = allDepts.FirstOrDefault(d => d.Id == deptId);
        while (current?.ParentDepartmentId != null)
        {
            result.Add(current.ParentDepartmentId.Value);
            current = allDepts.FirstOrDefault(d => d.Id == current.ParentDepartmentId.Value);
        }
        return result;
    }
}
```

- [x] **Step 5: Register the handler in DI**

In `src/PMS.Infrastructure/DependencyInjection.cs`:
1. Add `using PMS.Application.Organogram;` with the other using statements at the top
2. Inside the `AddInfrastructure()` method, after the existing handler registrations (around line 49), add:

```csharp
services.AddScoped<GetOrganogramQueryHandler>();
```

- [x] **Step 6: Run tests to verify they pass**

Run: `dotnet test tests/PMS.Application.Tests/ --filter "FullyQualifiedName~Organogram" -v minimal`
Expected: PASS (2 tests)

- [x] **Step 7: Commit**

```bash
git add src/PMS.Application/Organogram/ tests/PMS.Application.Tests/Organogram/ src/PMS.Infrastructure/DependencyInjection.cs
git commit -m "feat(organogram): add OrganogramNodeDto and query handler with role-based filtering"
```

---

## Task 2: API Endpoint
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Api/Controllers/OrganogramController.cs`

- [x] **Step 1: Create the OrganogramController**

```csharp
// src/PMS.Api/Controllers/OrganogramController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PMS.Application.Organogram;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
// TODO: Add [Authorize] when auth middleware is fully wired
public class OrganogramController : ControllerBase
{
    private readonly GetOrganogramQueryHandler _handler;

    public OrganogramController(GetOrganogramQueryHandler handler)
    {
        _handler = handler;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrganogramNodeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrganogramNodeDto>>> Get(CancellationToken ct)
    {
        // TODO: When auth is wired, scope by role:
        // - Employee role: pass ForEmployeeId = current user's employee ID
        // - Manager+: pass null (full org)
        var query = new GetOrganogramQuery(null, null);
        var result = await _handler.Handle(query, ct);
        return Ok(result);
    }
}
```

- [x] **Step 2: Verify the endpoint builds**

Run: `dotnet build src/PMS.Api/`
Expected: Build succeeded

- [x] **Step 3: Commit**

```bash
git add src/PMS.Api/Controllers/OrganogramController.cs
git commit -m "feat(organogram): add GET /api/v1/organogram endpoint"
```

---

## Task 3: JS Interop Layer
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Web/wwwroot/js/organogram-interop.js`
- Modify: `src/PMS.Web/wwwroot/index.html`

- [x] **Step 1: Add CDN scripts to index.html**

In `src/PMS.Web/wwwroot/index.html`, add in the `<body>` section alongside the existing scripts (after the Blazor framework script, before the closing `</body>` tag):

```html
<script src="https://cdn.jsdelivr.net/npm/d3@7"></script>
<script src="https://cdn.jsdelivr.net/npm/d3-org-chart@3"></script>
```

- [x] **Step 2: Create the organogram-interop.js interop file**

```javascript
// src/PMS.Web/wwwroot/js/organogram-interop.js
window.pmsOrganogram = {
    _chart: null,
    _dotNetRef: null,

    init: function (containerId, data, options, dotNetRef) {
        this._dotNetRef = dotNetRef;
        var container = document.getElementById(containerId);
        if (!container) return;

        this._chart = new d3.OrgChart()
            .container('#' + containerId)
            .data(data)
            .nodeWidth(function (d) { return d.data.nodeType === 'department' ? 240 : 200; })
            .nodeHeight(function (d) { return d.data.nodeType === 'department' ? 100 : 80; })
            .compactMarginBetween(function (d) { return 25; })
            .compactMarginPair(function (d) { return 50; })
            .neighbourMargin(function (a, b) { return 25; })
            .siblingsMargin(function (d) { return 25; })
            .childrenMargin(function (d) { return 60; })
            .nodeContent(function (d) { return window.pmsOrganogram._renderNode(d); })
            .onNodeClick(function (d) {
                if (window.pmsOrganogram._dotNetRef) {
                    window.pmsOrganogram._dotNetRef.invokeMethodAsync('OnNodeClickedJs', d.data.id, d.data.nodeType);
                }
            })
            .render();

        if (options && options.enableDragDrop) {
            // d3-org-chart supports drag to reparent natively
            this._chart.dragEnabled(true)
                .onNodeDrop(function (sourceId, targetId) {
                    if (window.pmsOrganogram._dotNetRef) {
                        window.pmsOrganogram._dotNetRef.invokeMethodAsync('OnNodeDroppedJs', sourceId, targetId);
                    }
                });
        }
    },

    _renderNode: function (d) {
        var data = d.data;
        if (data.nodeType === 'department') {
            return '<div style="background:#1c2333;border:2px solid #3b82f6;border-radius:10px;padding:16px 20px;width:100%;height:100%;font-family:system-ui,sans-serif;cursor:pointer">'
                + '<div style="color:#f0f3f6;font-size:14px;font-weight:700">' + data.name + '</div>'
                + '<div style="color:#8b949e;font-size:12px;margin-top:4px">Head: ' + (data.title || 'Unassigned') + '</div>'
                + '<div style="display:flex;gap:16px;margin-top:10px">'
                + '<div style="color:#3b82f6;font-size:11px"><span style="font-weight:700;font-size:14px">' + (data.employeeCount || 0) + '</span> people</div>'
                + '<div style="color:#6b7280;font-size:11px"><span style="font-weight:700;font-size:14px">' + (data.childDepartmentCount || 0) + '</span> sub-depts</div>'
                + '</div></div>';
        }

        // Employee node -- header banner style
        var initials = data.name.split(' ').map(function(n) { return n[0]; }).join('').substring(0, 2);
        var reportsText = data.directReportsCount > 0
            ? '<div style="color:#3b82f6;font-size:11px;margin-top:4px">' + data.directReportsCount + ' direct reports</div>'
            : '';
        var headBadge = data.isDepartmentHead
            ? '<span style="background:#f59e0b;color:#000;font-size:9px;padding:1px 5px;border-radius:3px;margin-left:6px">HEAD</span>'
            : '';

        return '<div style="background:#1c2333;border:2px solid #3b82f6;border-radius:8px;width:100%;height:100%;font-family:system-ui,sans-serif;overflow:hidden;cursor:pointer">'
            + '<div style="background:#3b82f6;padding:6px 12px;display:flex;align-items:center;gap:8px">'
            + '<div style="width:28px;height:28px;border-radius:50%;background:rgba(255,255,255,0.3);display:flex;align-items:center;justify-content:center;color:#fff;font-size:11px;font-weight:700;flex-shrink:0">' + initials + '</div>'
            + '<div style="color:#fff;font-size:12px;font-weight:600;overflow:hidden;text-overflow:ellipsis;white-space:nowrap">' + data.name + headBadge + '</div>'
            + '</div>'
            + '<div style="padding:6px 12px">'
            + '<div style="color:#8b949e;font-size:11px">' + (data.title || '') + '</div>'
            + reportsText
            + '</div></div>';
    },

    updateData: function (data) {
        if (this._chart) {
            this._chart.data(data).render();
        }
    },

    setCentered: function (nodeId) {
        if (this._chart) {
            this._chart.setCentered(nodeId).render();
        }
    },

    expandNode: function (nodeId) {
        if (this._chart) {
            this._chart.setExpanded(nodeId).render();
        }
    },

    collapseNode: function (nodeId) {
        if (this._chart) {
            this._chart.setExpanded(nodeId, false).render();
        }
    },

    destroy: function () {
        if (this._chart) {
            this._chart = null;
        }
        this._dotNetRef = null;
    }
};
```

- [x] **Step 3: Add script reference in index.html**

In `src/PMS.Web/wwwroot/index.html`, add after the d3-org-chart CDN script:

```html
<script src="js/organogram-interop.js"></script>
```

- [x] **Step 4: Verify the app builds**

Run: `dotnet build src/PMS.Web/`
Expected: Build succeeded

- [x] **Step 5: Commit**

```bash
git add src/PMS.Web/wwwroot/js/organogram-interop.js src/PMS.Web/wwwroot/index.html
git commit -m "feat(organogram): add d3-org-chart CDN and JS interop layer"
```

---

## Task 4: Blazor Client Models
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Web/Models/OrganogramModels.cs`

- [x] **Step 1: Create OrganogramModels**

```csharp
// src/PMS.Web/Models/OrganogramModels.cs
namespace PMS.Web.Models;

public class OrganogramNodeModel
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int DirectReportsCount { get; set; }
    public bool IsDepartmentHead { get; set; }
    public string NodeType { get; set; } = "employee";
    public int? EmployeeCount { get; set; }
    public int? ChildDepartmentCount { get; set; }
}
```

- [x] **Step 2: Verify it builds**

Run: `dotnet build src/PMS.Web/`
Expected: Build succeeded

- [x] **Step 3: Commit**

```bash
git add src/PMS.Web/Models/OrganogramModels.cs
git commit -m "feat(organogram): add Blazor client-side OrganogramNodeModel"
```

---

## Task 5: PmsOrganogram Wrapper Component
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Web/Components/PmsOrganogram.razor`

- [x] **Step 1: Create the reusable wrapper component**

```razor
@using Microsoft.JSInterop
@inject IJSRuntime JS
@implements IAsyncDisposable

<div id="@_containerId" style="width: 100%; height: 100%"></div>

@code {
    [Parameter] public List<Models.OrganogramNodeModel>? Data { get; set; }
    [Parameter] public bool EnableDragDrop { get; set; }
    [Parameter] public Guid? HighlightNodeId { get; set; }
    [Parameter] public EventCallback<(Guid Id, string NodeType)> OnNodeClicked { get; set; }
    [Parameter] public EventCallback<(Guid EmployeeId, Guid NewParentId)> OnNodeReassigned { get; set; }

    private DotNetObjectReference<PmsOrganogram>? _dotNetRef;
    private string _containerId = $"org-chart-{Guid.NewGuid():N}";
    private bool _chartInitialised;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Data != null && !_chartInitialised)
        {
            _chartInitialised = true;
            _dotNetRef = DotNetObjectReference.Create(this);
            var options = new { enableDragDrop = EnableDragDrop };
            await JS.InvokeVoidAsync("pmsOrganogram.init", _containerId, Data, options, _dotNetRef);

            if (HighlightNodeId.HasValue)
                await JS.InvokeVoidAsync("pmsOrganogram.setCentered", HighlightNodeId.Value.ToString());
        }
    }

    public async Task UpdateData(List<Models.OrganogramNodeModel> data)
    {
        Data = data;
        await JS.InvokeVoidAsync("pmsOrganogram.updateData", data);
    }

    public async Task CenterOnNode(Guid nodeId)
    {
        await JS.InvokeVoidAsync("pmsOrganogram.setCentered", nodeId.ToString());
    }

    public async Task ExpandNode(Guid nodeId)
    {
        await JS.InvokeVoidAsync("pmsOrganogram.expandNode", nodeId.ToString());
    }

    [JSInvokable]
    public async Task OnNodeClickedJs(string nodeId, string nodeType)
    {
        await OnNodeClicked.InvokeAsync((Guid.Parse(nodeId), nodeType));
    }

    [JSInvokable]
    public async Task OnNodeDroppedJs(string sourceId, string targetId)
    {
        await OnNodeReassigned.InvokeAsync((Guid.Parse(sourceId), Guid.Parse(targetId)));
    }

    public async ValueTask DisposeAsync()
    {
        try { await JS.InvokeVoidAsync("pmsOrganogram.destroy"); } catch { }
        _dotNetRef?.Dispose();
    }
}
```

- [x] **Step 2: Verify it builds**

Run: `dotnet build src/PMS.Web/`
Expected: Build succeeded

- [x] **Step 3: Commit**

```bash
git add src/PMS.Web/Components/PmsOrganogram.razor
git commit -m "feat(organogram): add reusable PmsOrganogram Blazor wrapper component"
```

---

## Task 6: Organogram Page
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Web/Pages/Organogram/Organogram.razor`

- [x] **Step 1: Create the Organogram page with search, breadcrumbs, and context menu**

```razor
@page "/organogram"
@using MudBlazor
@using PMS.Web.Models
@using PMS.Web.Components
@inject HttpClient Http
@inject NavigationManager Nav

<PageTitle>Organogram</PageTitle>

<MudStack Spacing="2" Class="pa-4" Style="height: calc(100vh - 64px)">
    @* Header: title + search *@
    <MudStack Row="true" AlignItems="AlignItems.Center" Spacing="2">
        <MudText Typo="Typo.h5" Style="font-weight: 700">Organogram</MudText>
        <MudSpacer />
        <MudAutocomplete T="OrganogramNodeModel"
                         @bind-Value="_selectedSearchResult"
                         SearchFunc="SearchNodes"
                         ToStringFunc="@(n => FormatSearchResult(n))"
                         Placeholder="Search employees or departments..."
                         Variant="Variant.Outlined"
                         Dense="true"
                         Style="max-width: 400px"
                         Adornment="Adornment.Start"
                         AdornmentIcon="@Icons.Material.Filled.Search"
                         DebounceInterval="300"
                         ValueChanged="OnSearchResultSelected" />
    </MudStack>

    @* Breadcrumbs *@
    <MudBreadcrumbs Items="_breadcrumbs" Separator=">" MaxItems="5">
        <ItemTemplate Context="item">
            <MudButton Variant="Variant.Text" Size="Size.Small"
                       OnClick="@(() => OnBreadcrumbClicked(item))">
                @item.Text
            </MudButton>
        </ItemTemplate>
    </MudBreadcrumbs>

    @* Chart area *@
    @if (_loading)
    {
        <MudStack AlignItems="AlignItems.Center" Justify="Justify.Center" Style="flex: 1">
            <MudProgressCircular Indeterminate="true" />
            <MudText Typo="Typo.body2" Color="Color.Secondary">Loading organisation data...</MudText>
        </MudStack>
    }
    else if (_error != null)
    {
        <MudAlert Severity="Severity.Error" Variant="Variant.Filled" Class="mb-4">
            @_error
            <MudButton Variant="Variant.Text" Color="Color.Inherit" OnClick="LoadData" Class="ml-4">Retry</MudButton>
        </MudAlert>
    }
    else
    {
        <div style="flex: 1; background: #0d1117; border-radius: 8px; overflow: hidden; position: relative">
            <PmsOrganogram @ref="_chart"
                           Data="_nodes"
                           EnableDragDrop="_isHrAdmin"
                           OnNodeClicked="HandleNodeClicked"
                           OnNodeReassigned="HandleNodeReassigned" />
        </div>
    }
</MudStack>

@* Context menu -- triggered programmatically via left-click on nodes *@
<MudPopover Open="_contextMenuOpen" AnchorOrigin="Origin.BottomCenter" TransformOrigin="Origin.TopCenter"
            Style="@($"position:fixed;left:{_menuX}px;top:{_menuY}px")">
    <MudPaper Elevation="8" Class="pa-1" Style="min-width: 180px">
        @if (_contextNodeType == "employee")
        {
            <MudMenuItem OnClick="@(() => { _contextMenuOpen = false; Nav.NavigateTo($"/employees/{_contextNodeId}"); })">View Profile</MudMenuItem>
            <MudMenuItem OnClick="@(() => { _contextMenuOpen = false; Nav.NavigateTo($"/goals?employeeId={_contextNodeId}"); })">View Goals</MudMenuItem>
            <MudMenuItem OnClick="@(() => { _contextMenuOpen = false; ViewTeam(_contextNodeId); })">View Team</MudMenuItem>
            @if (_isHrAdmin)
            {
                <MudDivider />
                <MudMenuItem OnClick="@(() => { _contextMenuOpen = false; _showReassignDialog = true; })">Reassign Manager</MudMenuItem>
                <MudMenuItem OnClick="@(() => { _contextMenuOpen = false; _showMoveDeptDialog = true; })">Move to Department</MudMenuItem>
            }
        }
        else if (_contextNodeType == "department")
        {
            <MudMenuItem OnClick="@(() => { _contextMenuOpen = false; Nav.NavigateTo($"/departments/{_contextNodeId}"); })">View Department</MudMenuItem>
            <MudMenuItem OnClick="@(() => { _contextMenuOpen = false; ExpandDepartment(_contextNodeId); })">View Employees</MudMenuItem>
        }
    </MudPaper>
</MudPopover>

@* Reassign Manager dialog (HR Admin) *@
<MudDialog @bind-Visible="_showReassignDialog" Options="new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true }">
    <TitleContent>Reassign Manager</TitleContent>
    <DialogContent>
        <MudAlert Severity="Severity.Warning" Class="mb-3" Dense="true">
            This change will take effect immediately but may be overwritten on the next Sage data sync.
            To make this change permanent, also update the employee's record in Sage.
        </MudAlert>
        <MudAutocomplete T="OrganogramNodeModel"
                         @bind-Value="_reassignTarget"
                         SearchFunc="@(v => SearchNodes(v, default))"
                         ToStringFunc="@(n => FormatSearchResult(n))"
                         Label="New Manager"
                         Placeholder="Search for new manager..." />
    </DialogContent>
    <DialogActions>
        <MudButton OnClick="@(() => _showReassignDialog = false)">Cancel</MudButton>
        <MudButton Color="Color.Primary" OnClick="ConfirmReassign">Reassign</MudButton>
    </DialogActions>
</MudDialog>

@* Move to Department dialog (HR Admin) *@
<MudDialog @bind-Visible="_showMoveDeptDialog" Options="new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true }">
    <TitleContent>Move to Department</TitleContent>
    <DialogContent>
        <MudAlert Severity="Severity.Warning" Class="mb-3" Dense="true">
            This change will take effect immediately but may be overwritten on the next Sage data sync.
            To make this change permanent, also update the employee's record in Sage.
        </MudAlert>
        <MudAutocomplete T="OrganogramNodeModel"
                         @bind-Value="_moveDeptTarget"
                         SearchFunc="@((v, ct) => Task.FromResult(_nodes?.Where(n => n.NodeType == "department" && n.Name.Contains(v ?? "", StringComparison.OrdinalIgnoreCase)).Take(10) ?? Enumerable.Empty<OrganogramNodeModel>()))"
                         ToStringFunc="@(n => n?.Name ?? "")"
                         Label="Target Department"
                         Placeholder="Search for department..." />
    </DialogContent>
    <DialogActions>
        <MudButton OnClick="@(() => _showMoveDeptDialog = false)">Cancel</MudButton>
        <MudButton Color="Color.Primary" OnClick="ConfirmMoveDept">Move</MudButton>
    </DialogActions>
</MudDialog>

@code {
    private PmsOrganogram? _chart;
    private List<OrganogramNodeModel>? _nodes;
    private bool _loading = true;
    private string? _error;
    private bool _isHrAdmin = false; // TODO: set from auth state
    private OrganogramNodeModel? _selectedSearchResult;

    // Context menu state
    private bool _contextMenuOpen;
    private Guid _contextNodeId;
    private string _contextNodeType = "";
    private double _menuX, _menuY;

    // Breadcrumbs
    private List<BreadcrumbItem> _breadcrumbs = new() { new("All", "#") };

    // HR Admin dialogs
    private bool _showReassignDialog;
    private bool _showMoveDeptDialog;
    private OrganogramNodeModel? _reassignTarget;
    private OrganogramNodeModel? _moveDeptTarget;

    protected override async Task OnInitializedAsync()
    {
        await LoadData();
    }

    private async Task LoadData()
    {
        _loading = true;
        _error = null;
        StateHasChanged();

        try
        {
            _nodes = await Http.GetFromJsonAsync<List<OrganogramNodeModel>>("api/v1/organogram");
            _loading = false;
        }
        catch
        {
            _error = "Could not load organisation data. Please try again.";
            _loading = false;
        }
    }

    private async Task HandleNodeClicked((Guid Id, string NodeType) args)
    {
        _contextNodeId = args.Id;
        _contextNodeType = args.NodeType;
        // TODO: get click coordinates from JS for better positioning
        _menuX = 400; _menuY = 300;
        _contextMenuOpen = true;
        StateHasChanged();
    }

    private async Task HandleNodeReassigned((Guid EmployeeId, Guid NewParentId) args)
    {
        // Drag-and-drop: show confirmation then call API
        _contextNodeId = args.EmployeeId;
        _reassignTarget = _nodes?.FirstOrDefault(n => n.Id == args.NewParentId);
        _showReassignDialog = true;
        StateHasChanged();
    }

    private string FormatSearchResult(OrganogramNodeModel? n)
    {
        if (n == null) return "";
        if (n.NodeType == "department")
            return $"{n.Name} ({n.EmployeeCount ?? 0} employees)";
        return $"{n.Name} -- {n.Title ?? "No title"} ({n.DepartmentName ?? ""})";
    }

    private Task<IEnumerable<OrganogramNodeModel>> SearchNodes(string? value, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(value) || _nodes == null)
            return Task.FromResult(Enumerable.Empty<OrganogramNodeModel>());
        return Task.FromResult(_nodes
            .Where(n => n.Name.Contains(value, StringComparison.OrdinalIgnoreCase))
            .Take(10));
    }

    private async Task OnSearchResultSelected(OrganogramNodeModel? node)
    {
        if (node == null || _chart == null) return;
        await _chart.CenterOnNode(node.Id);
        UpdateBreadcrumbs(node);
    }

    private async Task ViewTeam(Guid nodeId)
    {
        if (_chart == null) return;
        await _chart.CenterOnNode(nodeId);
        var node = _nodes?.FirstOrDefault(n => n.Id == nodeId);
        if (node != null) UpdateBreadcrumbs(node);
    }

    private async Task ExpandDepartment(Guid nodeId)
    {
        if (_chart == null) return;
        await _chart.ExpandNode(nodeId);
        var node = _nodes?.FirstOrDefault(n => n.Id == nodeId);
        if (node != null) UpdateBreadcrumbs(node);
    }

    private void OnBreadcrumbClicked(BreadcrumbItem item)
    {
        if (item.Text == "All" && _chart != null)
        {
            _breadcrumbs = new() { new("All", "#") };
            // Reset zoom to root
            _ = _chart.CenterOnNode(_nodes?.FirstOrDefault(n => n.ParentId == null)?.Id ?? Guid.Empty);
        }
    }

    private void UpdateBreadcrumbs(OrganogramNodeModel node)
    {
        _breadcrumbs = new() { new("All", "#"), new(node.Name, "#") };
        StateHasChanged();
    }

    private async Task ConfirmReassign()
    {
        if (_reassignTarget == null) return;
        try
        {
            var update = new { ManagerId = _reassignTarget.Id };
            var response = await Http.PutAsJsonAsync($"api/v1/employees/{_contextNodeId}", update);
            if (response.IsSuccessStatusCode)
            {
                _showReassignDialog = false;
                await LoadData(); // Refresh chart
            }
        }
        catch { /* TODO: show snackbar error */ }
    }

    private async Task ConfirmMoveDept()
    {
        if (_moveDeptTarget == null) return;
        try
        {
            var update = new { DepartmentId = _moveDeptTarget.Id };
            var response = await Http.PutAsJsonAsync($"api/v1/employees/{_contextNodeId}", update);
            if (response.IsSuccessStatusCode)
            {
                _showMoveDeptDialog = false;
                await LoadData(); // Refresh chart
            }
        }
        catch { /* TODO: show snackbar error */ }
    }
}
```

- [x] **Step 2: Verify it builds**

Run: `dotnet build src/PMS.Web/`
Expected: Build succeeded

- [x] **Step 3: Commit**

```bash
git add src/PMS.Web/Pages/Organogram/
git commit -m "feat(organogram): add Organogram page with search, breadcrumbs, context menu, and HR Admin dialogs"
```

---

## Task 7: Navigation Integration
[^ toc](#table-of-contents)

**Files:**
- Modify: `src/PMS.Web/Layout/NavMenu.razor`

- [x] **Step 1: Add Organogram link to NavMenu**

In the Organisation `MudNavGroup` section, add as the first item before Directory:

```razor
<MudNavLink Href="/organogram" Icon="@Icons.Material.Filled.AccountTree">Organogram</MudNavLink>
```

- [x] **Step 2: Verify it builds and the nav link appears**

Run: `dotnet build src/PMS.Web/`
Expected: Build succeeded

- [x] **Step 3: Commit**

```bash
git add src/PMS.Web/Layout/NavMenu.razor
git commit -m "feat(organogram): add Organogram link to sidebar navigation"
```

---

## Task 8: My Team Dashboard Widget
[^ toc](#table-of-contents)

**Files:**
- Modify: `src/PMS.Web/Pages/Dashboard.razor`

- [x] **Step 1: Add My Team card to Dashboard**

Add after the existing metric cards grid, inside the main layout:

```razor
<MudPaper Elevation="0" Class="pa-4 mt-4" Style="border: 1px solid var(--mud-palette-lines-default); border-radius: 8px">
    <MudStack Row="true" AlignItems="AlignItems.Center" Class="mb-3">
        <MudIcon Icon="@Icons.Material.Filled.People" Size="Size.Small" />
        <MudText Typo="Typo.subtitle1" Style="font-weight: 600">My Team</MudText>
        <MudSpacer />
        <MudButton Variant="Variant.Text"
                   Size="Size.Small"
                   EndIcon="@Icons.Material.Filled.OpenInNew"
                   Href="/organogram">
            View in Organogram
        </MudButton>
    </MudStack>
    <MudText Typo="Typo.body2" Color="Color.Secondary">
        View your team structure and reporting relationships in the Organogram.
    </MudText>
</MudPaper>
```

- [x] **Step 2: Verify it builds**

Run: `dotnet build src/PMS.Web/`
Expected: Build succeeded

- [x] **Step 3: Commit**

```bash
git add src/PMS.Web/Pages/Dashboard.razor
git commit -m "feat(organogram): add My Team widget to Dashboard with Organogram link"
```

---

## Task 9: Integration Testing
[^ toc](#table-of-contents)

**Files:**
- No new files -- manual verification

- [x] **Step 1: Build the full solution**

Run: `dotnet build` (from worktree root)
Expected: Build succeeded, 0 errors

- [x] **Step 2: Run all tests**

Run: `dotnet test` (from worktree root)
Expected: All tests pass (existing 48 + new organogram tests)

- [x] **Step 3: Start the API and verify the endpoint**

Run: `dotnet watch --project src/PMS.Api`
Then in another terminal: `curl -s http://localhost:5000/api/v1/organogram | head -c 500`
Expected: JSON array of organogram nodes (employee and department entries)

- [x] **Step 4: Start the Blazor app and verify the page**

Run: `dotnet watch --project src/PMS.Web`
Navigate to: `http://localhost:5001/organogram`
Expected: Organogram renders with department and employee cards, search bar works, context menu appears on node click

- [x] **Step 5: Commit any final fixes**

```bash
git add -A
git commit -m "fix(organogram): integration fixes from manual testing"
```

---

## Task 10: d3-flextree Dependency and Unified Tree
[^ toc](#table-of-contents)

**Status:** Done

Replaced d3-org-chart with d3-flextree for a unified department/employee tree. d3-flextree provides better control over node sizing and layout for mixed node types. The unified tree renders departments and employees in a single hierarchy instead of separate zoomed views.

---

## Task 11: Focus Drill-Down with Accumulating Breadcrumbs
[^ toc](#table-of-contents)

**Status:** Done

Added focus drill-down via a magnifier floating action icon on each node. Clicking focus filters the tree to the selected node's subtree. Breadcrumbs accumulate as the user drills deeper (e.g., "All -> Engineering -> Platform Team"). Clicking a breadcrumb navigates back to that level.

---

## Task 12: Collapsible Detail Panel with Embedded Entity Forms
[^ toc](#table-of-contents)

**Status:** Done

Replaced the popup context menu with a click-to-select interaction that opens a collapsible right detail panel. The panel embeds the actual EmployeeDetail or DepartmentDetail form component using an `Embedded=true` parameter, providing full entity detail and in-place editing without navigating away from the organogram.

---

## Task 13: Node Icons, Selection Highlight, and Floating Action Buttons
[^ toc](#table-of-contents)

**Status:** Done

Added MudBlazor icons to node cards: Crown for department heads, People for employees, AccountTree for departments. Selected nodes receive a highlight border. Two floating action icons appear outside each card: magnifier (focus/drill-down) and expand tree (recursive expand).

---

## Task 14: In-Place Editing via Embedded Parameter
[^ toc](#table-of-contents)

**Status:** Done

Added `Embedded=true` parameter to EmployeeDetail and DepartmentDetail forms. When embedded, the forms render without their own page chrome (no breadcrumbs, no back button) and support in-place editing directly within the organogram detail panel.

---

## Task 15: Colour Palette Customisation
[^ toc](#table-of-contents)

**Status:** Done

Updated node card colour scheme:
- Department cards: black background (#000000), gray border (#7a7a7a), white subtitle text
- Employee cards: dark background (#1c2333), blue header (#3b82f6), white body text
- Chart background: white with dark connection lines (#4b5563, 2px)
- Compact mode enabled for narrower subtrees

---

## Task 16: Employee Directory Grid Enhancements
[^ toc](#table-of-contents)

**Status:** Done

Enhanced the Employee Directory page with:
- Excel-style inline column header filters (Department, Role, Channel, Status)
- Sortable columns (click header to toggle ascending/descending)
- Pagination with 25 default, options 10/25/50/100
- Avatar initials column with consistent colours derived from name
- Manager column showing reporting line
- Channel indicator (Web/WhatsApp icons)
- Quick actions: View Profile, View Goals, View in Organogram
- CSV export of filtered results
- Dense/comfortable toggle
- Search across name, email, title, department, role
- Status defaults to Active filter

---

## Task 17: Excel-Style Column Filters and Organogram Highlight Navigation
[^ toc](#table-of-contents)

**Status:** Done

Connected the Employee Directory to the Organogram via "View in Organogram" quick action. Navigates to `/organogram?highlight={id}` which auto-selects the employee, expands their ancestor nodes, and centers the chart on their position. Removed Departments from the Organisation nav group -- only Organogram and Directory remain.

---

## Task 18: Safari Compatibility Fixes
[^ toc](#table-of-contents)

**Status:** Done

Fixed critical Safari compatibility issues with d3-org-chart's foreignObject elements. Safari's WebKit engine breaks when ANY DOM changes are made to foreignObject elements after initial render. Key changes:

- Established the foreignObject rule: NEVER modify foreignObject DOM after initial render
- Selection highlight changed from border overlay to SVG rect glow BEHIND the card (insertBefore first child)
- Selection/clear uses `_updateSelectionClass()` which only modifies SVG elements, never foreignObject
- `setActiveNodeCentered(false)` prevents d3-org-chart internal re-render on click
- `duration(0)` wrapper on render for Safari
- ResizeObserver only updates SVG width/height, never calls render()
- Node templates simplified: no position:absolute, no overflow:visible, no inline SVGs (all break Safari foreignObject)
- Centering uses d3 zoom transform with centerG offset calculation, not setCentered().render()

---

## Task 19: SVG Hover Action Icons
[^ toc](#table-of-contents)

**Status:** Done

Replaced always-visible floating action icons with three SVG hover action icons above each card:

- Hidden d3-org-chart's built-in expand/collapse button (nodeButtonWidth/Height = 0) due to spatial overlap issues
- Three SVG icons appear on hover (hidden by default):
  1. Magnifier -- drill-down/focus into subtree
  2. Tree -- expand full hierarchy recursively + auto-fit
  3. Chevron -- toggle next level (expand/collapse one level)
- Double-click on card triggers toggle next level (same as chevron)
- Icons are pure SVG elements appended to node g elements (not inside foreignObject)
- Invisible hit area rect above cards extends hover zone to icons
- Dark icon colours (#374151) for white chart background
- Text glyphs for dept head badge instead of inline SVGs

---

## Summary
[^ toc](#table-of-contents)

| Task | Description | Status |
|------|-------------|--------|
| 1 | DTO + Query Handler + Tests | Done |
| 2 | API Endpoint | Done |
| 3 | JS Interop Layer | Done |
| 4 | Blazor Client Models | Done |
| 5 | PmsOrganogram Wrapper Component | Done |
| 6 | Organogram Page (search, breadcrumbs, context menu, HR Admin dialogs) | Done |
| 7 | Navigation Integration | Done |
| 8 | Dashboard Widget | Done |
| 9 | Integration Testing | Done |
| 10 | d3-flextree dependency + unified department/employee tree | Done |
| 11 | Focus drill-down with accumulating breadcrumbs | Done |
| 12 | Collapsible detail panel with embedded entity forms | Done |
| 13 | Node icons, selection highlight, floating action buttons | Done |
| 14 | In-place editing (Embedded parameter on detail forms) | Done |
| 15 | Colour palette customisation | Done |
| 16 | Employee Directory grid enhancements (filters, sorting, pagination, avatars, actions, export) | Done |
| 17 | Excel-style column filters + organogram highlight navigation | Done |
| 18 | Safari compatibility fixes (foreignObject rule, SVG overlays, zoom-based centering) | Done |
| 19 | SVG hover action icons (three icons, hidden built-in button, double-click) | Done |
| **Total** | **19 tasks** | **All complete** |
