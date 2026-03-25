using Microsoft.AspNetCore.Mvc;
using PMS.Application.Employees.Commands;
using PMS.Application.Employees.DTOs;
using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class EmployeesController : ControllerBase
{
    private readonly IRepository<Employee> _empRepo;
    private readonly UpdateEmployeeCommandHandler _updateHandler;

    public EmployeesController(IRepository<Employee> empRepo, UpdateEmployeeCommandHandler updateHandler)
    {
        _empRepo = empRepo;
        _updateHandler = updateHandler;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, CancellationToken ct)
    {
        var employees = await _empRepo.FindAsync(
            e => true, ct,
            e => e.Department!,
            e => e.Manager!);

        IEnumerable<Employee> filtered = employees;

        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term) && term.Length >= 2)
        {
            var lower = term.ToLower();
            filtered = filtered
                .Where(e => e.FullName.ToLower().Contains(lower) || (e.Email?.ToLower().Contains(lower) ?? false))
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
            emp.Goals.Select(g => new GoalSummaryDto(g.Id, g.Title, g.Status.ToString())).ToList()
        );
        return Ok(detail);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEmployeeCommand command, CancellationToken ct)
    {
        await _updateHandler.Handle(command with { EmployeeId = id }, ct);
        return NoContent();
    }
}
