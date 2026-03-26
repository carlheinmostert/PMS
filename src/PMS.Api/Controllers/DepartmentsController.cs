using Microsoft.AspNetCore.Mvc;
using PMS.Application.Common;
using PMS.Application.Departments.Commands;
using PMS.Application.Departments.DTOs;
using PMS.Application.Employees.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class DepartmentsController : ControllerBase
{
    private readonly IRepository<Department> _deptRepo;
    private readonly IRepository<Employee> _empRepo;
    private readonly UpdateDepartmentCommandHandler _updateHandler;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<DepartmentsController> _logger;

    public DepartmentsController(
        IRepository<Department> deptRepo,
        IRepository<Employee> empRepo,
        UpdateDepartmentCommandHandler updateHandler,
        ICurrentUserService currentUser,
        ILogger<DepartmentsController> logger)
    {
        _deptRepo = deptRepo;
        _empRepo = empRepo;
        _updateHandler = updateHandler;
        _currentUser = currentUser;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, CancellationToken ct)
    {
        var userId = _currentUser.EmployeeId;
        if (userId == Guid.Empty)
            return Ok(Array.Empty<DepartmentDto>());

        var caller = await _empRepo.GetByIdAsync(userId, ct);
        if (caller is null)
            return Ok(Array.Empty<DepartmentDto>());

        var role = caller.Role;

        // Build search predicate -- push to database
        var term = search?.Trim();
        var hasSearch = !string.IsNullOrEmpty(term) && term.Length >= 2;
        var lower = hasSearch ? term!.ToLower() : "";

        IReadOnlyList<Department> depts;

        if (role.HasFlag(Role.HRAdmin) || role.HasFlag(Role.Executive))
        {
            // See all departments
            depts = hasSearch
                ? await _deptRepo.FindAsync(d => d.Name.ToLower().Contains(lower), ct, d => d.Head!, d => d.Employees)
                : await _deptRepo.FindAsync(d => true, ct, d => d.Head!, d => d.Employees);

            _logger.LogInformation("Departments list: full access for {Role} user {UserId}", role, userId);
        }
        else if (role.HasFlag(Role.DepartmentHead) && caller.DepartmentId.HasValue)
        {
            // See own department + child departments (subtree)
            var allDepts = await _deptRepo.FindAsync(d => true, ct, d => d.Head!, d => d.Employees);
            var subtreeIds = GetDepartmentAndDescendants(caller.DepartmentId.Value, allDepts);

            depts = allDepts.Where(d => subtreeIds.Contains(d.Id)).ToList().AsReadOnly();

            if (hasSearch)
                depts = depts.Where(d => d.Name.ToLower().Contains(lower)).ToList().AsReadOnly();

            _logger.LogInformation("Departments list: DeptHead subtree for user {UserId}, {Count} departments", userId, depts.Count);
        }
        else if (role.HasFlag(Role.Manager))
        {
            // See own department + departments of direct reports
            var reports = await _empRepo.FindAsync(e => e.ManagerId == userId, ct);
            var deptIds = reports
                .Where(e => e.DepartmentId.HasValue)
                .Select(e => e.DepartmentId!.Value)
                .ToHashSet();

            if (caller.DepartmentId.HasValue)
                deptIds.Add(caller.DepartmentId.Value);

            depts = await _deptRepo.FindAsync(
                d => deptIds.Contains(d.Id), ct,
                d => d.Head!, d => d.Employees);

            if (hasSearch)
                depts = depts.Where(d => d.Name.ToLower().Contains(lower)).ToList().AsReadOnly();

            _logger.LogInformation("Departments list: Manager scope for user {UserId}, {Count} departments", userId, depts.Count);
        }
        else
        {
            // Employee -- only own department
            if (!caller.DepartmentId.HasValue)
                return Ok(Array.Empty<DepartmentDto>());

            var deptId = caller.DepartmentId.Value;
            depts = hasSearch
                ? await _deptRepo.FindAsync(d => d.Id == deptId && d.Name.ToLower().Contains(lower), ct, d => d.Head!, d => d.Employees)
                : await _deptRepo.FindAsync(d => d.Id == deptId, ct, d => d.Head!, d => d.Employees);
        }

        IEnumerable<Department> result = depts;
        if (hasSearch)
            result = result.Take(20);

        return Ok(result.Select(d => new DepartmentDto(
            d.Id, d.Name, d.HeadId, d.ParentDepartmentId,
            d.Employees.Count, d.Head?.FullName
        )).ToList());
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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var dept = await _deptRepo.GetByIdAsync(id, ct,
            d => d.Head!,
            d => d.Employees,
            d => d.ParentDepartment!,
            d => d.ChildDepartments);

        if (dept is null) return NotFound();

        return Ok(new DepartmentDetailDto(
            dept.Id, dept.Name, dept.HeadId, dept.ParentDepartmentId,
            dept.Head?.FullName, dept.ParentDepartment?.Name,
            dept.Employees.Select(e => new EmployeeSummaryDto(e.Id, e.FullName)).ToList(),
            dept.ChildDepartments.Select(c => new DepartmentSummaryDto(c.Id, c.Name)).ToList()
        ));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDepartmentCommand command, CancellationToken ct)
    {
        if (!_currentUser.IsInRole(Role.HRAdmin))
            return Forbid();

        await _updateHandler.Handle(command with { DepartmentId = id }, ct);
        _logger.LogInformation("Department updated: {DepartmentId}", id);
        return NoContent();
    }
}
