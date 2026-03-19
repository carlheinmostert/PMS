using Microsoft.AspNetCore.Mvc;
using PMS.Application.Departments.Commands;
using PMS.Application.Departments.DTOs;
using PMS.Application.Employees.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class DepartmentsController : ControllerBase
{
    private readonly IRepository<Department> _deptRepo;
    private readonly UpdateDepartmentCommandHandler _updateHandler;

    public DepartmentsController(IRepository<Department> deptRepo, UpdateDepartmentCommandHandler updateHandler)
    {
        _deptRepo = deptRepo;
        _updateHandler = updateHandler;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var depts = await _deptRepo.FindAsync(
            d => true, ct,
            d => d.Head!,
            d => d.Employees);

        return Ok(depts.Select(d => new DepartmentDto(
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
            d => d.ParentDepartment!);

        if (dept is null) return NotFound();

        return Ok(new DepartmentDetailDto(
            dept.Id, dept.Name, dept.HeadId, dept.ParentDepartmentId,
            dept.Head?.FullName, dept.ParentDepartment?.Name,
            dept.Employees.Select(e => new EmployeeSummaryDto(e.Id, e.FullName)).ToList()
        ));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDepartmentCommand command, CancellationToken ct)
    {
        await _updateHandler.Handle(command with { DepartmentId = id }, ct);
        return NoContent();
    }
}
