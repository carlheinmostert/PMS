using Microsoft.AspNetCore.Mvc;
using PMS.Application.Common;
using PMS.Application.Employees.Commands;
using PMS.Application.Employees.DTOs;
using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class EmployeesController : ControllerBase
{
    private readonly IRepository<Employee> _empRepo;
    private readonly UpdateEmployeeCommandHandler _updateHandler;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<EmployeesController> _logger;

    public EmployeesController(
        IRepository<Employee> empRepo,
        UpdateEmployeeCommandHandler updateHandler,
        ICurrentUserService currentUser,
        ILogger<EmployeesController> logger)
    {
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
            return Ok(Array.Empty<EmployeeDto>());

        var caller = await _empRepo.GetByIdAsync(userId, ct);
        if (caller is null)
            return Ok(Array.Empty<EmployeeDto>());

        var role = caller.Role;

        IEnumerable<Employee> employees;

        if (role.HasFlag(Role.HRAdmin) || role.HasFlag(Role.Executive))
        {
            // See all employees
            employees = await _empRepo.FindAsync(
                e => true, ct,
                e => e.Department!,
                e => e.Manager!);
        }
        else if (role.HasFlag(Role.DepartmentHead) && caller.DepartmentId.HasValue)
        {
            // See all employees in their department
            var deptId = caller.DepartmentId.Value;
            employees = await _empRepo.FindAsync(
                e => e.DepartmentId == deptId, ct,
                e => e.Department!,
                e => e.Manager!);
        }
        else if (role.HasFlag(Role.Manager))
        {
            // See themselves + direct reports
            employees = await _empRepo.FindAsync(
                e => e.Id == userId || e.ManagerId == userId, ct,
                e => e.Department!,
                e => e.Manager!);
        }
        else
        {
            // Employee -- only themselves
            employees = await _empRepo.FindAsync(
                e => e.Id == userId, ct,
                e => e.Department!,
                e => e.Manager!);
        }

        // Apply search filter -- push to database-compatible expressions
        var term = search?.Trim();
        var hasSearch = !string.IsNullOrEmpty(term) && term.Length >= 2;

        IEnumerable<Employee> filtered = employees;
        if (hasSearch)
        {
            var lower = term!.ToLower();
            filtered = filtered
                .Where(e => (e.FirstName + " " + e.LastName).ToLower().Contains(lower) ||
                            e.Email.ToLower().Contains(lower))
                .Take(20);
        }

        var dtos = filtered.Select(e => new EmployeeDto(
            e.Id, e.FirstName, e.LastName, e.FullName, e.Email,
            e.Title, e.Role, e.DepartmentId, e.ManagerId,
            e.PhoneNumber, e.PreferredChannel, e.HireDate,
            e.Status, e.JobLevel,
            e.Department?.Name, e.Manager?.FullName
        )).ToList();
        return Ok(dtos);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var emp = await _empRepo.GetByIdAsync(id, ct,
            e => e.Department!,
            e => e.Manager!,
            e => e.DirectReports,
            e => e.Goals);

        if (emp is null) return NotFound();

        var detail = new EmployeeDetailDto(
            emp.Id, emp.FirstName, emp.LastName, emp.FullName, emp.Email,
            emp.Title, emp.Role, emp.DepartmentId, emp.ManagerId,
            emp.PhoneNumber, emp.PreferredChannel, emp.HireDate,
            emp.Status, emp.JobLevel,
            emp.Department?.Name, emp.Manager?.FullName,
            emp.DirectReports.Select(dr => new EmployeeSummaryDto(dr.Id, dr.FullName)).ToList(),
            emp.Goals.Count,
            emp.Goals.Select(g => new GoalSummaryDto(g.Id, g.Title, g.Status.ToString())).ToList(),
            emp.HasPinSetup,
            emp.PinFailedAttempts,
            emp.IsPinLocked,
            emp.PinLockedUntil
        );
        return Ok(detail);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEmployeeCommand command, CancellationToken ct)
    {
        var userId = _currentUser.EmployeeId;
        var role = _currentUser.Role;

        // HRAdmin can update anyone
        if (!role.HasFlag(Role.HRAdmin))
        {
            if (id == userId)
            {
                // Employee can update own profile -- allowed
            }
            else if (role.HasFlag(Role.Manager) || role.HasFlag(Role.DepartmentHead) || role.HasFlag(Role.Executive))
            {
                // Manager+ can update reports -- verify they manage this employee
                var target = await _empRepo.GetByIdAsync(id, ct);
                if (target is null) return NotFound();
                if (target.ManagerId != userId && !role.HasFlag(Role.Executive))
                    return Forbid();
            }
            else
            {
                return Forbid();
            }
        }

        await _updateHandler.Handle(command with { EmployeeId = id }, ct);
        _logger.LogInformation("Employee updated: {EmployeeId}", id);
        return NoContent();
    }

    [HttpPut("{id:guid}/reset-pin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ResetPin(Guid id, CancellationToken ct)
    {
        if (!_currentUser.IsInRole(Role.HRAdmin))
            return Forbid();

        var emp = await _empRepo.GetByIdAsync(id, ct);
        if (emp is null) return NotFound();

        emp.PinHash = null;
        emp.ResetPinAttempts();
        await _empRepo.UpdateAsync(emp, ct);
        _logger.LogInformation("PIN reset for employee {EmployeeId}", id);
        return NoContent();
    }

    [HttpPut("{id:guid}/unlock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Unlock(Guid id, CancellationToken ct)
    {
        if (!_currentUser.IsInRole(Role.HRAdmin))
            return Forbid();

        var emp = await _empRepo.GetByIdAsync(id, ct);
        if (emp is null) return NotFound();

        emp.ResetPinAttempts();
        await _empRepo.UpdateAsync(emp, ct);
        _logger.LogInformation("Employee unlocked: {EmployeeId}", id);
        return NoContent();
    }
}
