using Microsoft.AspNetCore.Mvc;
using PMS.Application.Employees.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class EmployeesController : ControllerBase
{
    private readonly IRepository<Employee> _empRepo;

    public EmployeesController(IRepository<Employee> empRepo)
    {
        _empRepo = empRepo;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var employees = await _empRepo.GetAllAsync(ct);
        var dtos = employees.Select(e => new EmployeeDto(
            e.Id, e.FirstName, e.LastName, e.FullName, e.Email,
            e.Title, e.Role, e.DepartmentId, e.ManagerId
        )).ToList();
        return Ok(dtos);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var emp = await _empRepo.GetByIdAsync(id, ct);
        if (emp is null) return NotFound();
        return Ok(new EmployeeDto(
            emp.Id, emp.FirstName, emp.LastName, emp.FullName, emp.Email,
            emp.Title, emp.Role, emp.DepartmentId, emp.ManagerId
        ));
    }
}
