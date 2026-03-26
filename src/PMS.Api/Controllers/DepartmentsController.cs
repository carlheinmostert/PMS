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
    private readonly UpdateDepartmentCommandHandler _updateHandler;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<DepartmentsController> _logger;

    public DepartmentsController(
        IRepository<Department> deptRepo,
        UpdateDepartmentCommandHandler updateHandler,
        ICurrentUserService currentUser,
        ILogger<DepartmentsController> logger)
    {
        _deptRepo = deptRepo;
        _updateHandler = updateHandler;
        _currentUser = currentUser;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, CancellationToken ct)
    {
        var depts = await _deptRepo.FindAsync(
            d => true, ct,
            d => d.Head!,
            d => d.Employees);

        IEnumerable<Department> filtered = depts;

        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term) && term.Length >= 2)
        {
            var lower = term.ToLower();
            filtered = filtered
                .Where(d => d.Name.ToLower().Contains(lower))
                .Take(20);
        }

        return Ok(filtered.Select(d => new DepartmentDto(
            d.Id, d.Name, d.HeadId, d.ParentDepartmentId,
            d.Employees.Count, d.Head?.FullName
        )).ToList());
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
