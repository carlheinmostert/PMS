using Microsoft.AspNetCore.Mvc;
using PMS.Application.Departments.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class DepartmentsController : ControllerBase
{
    private readonly IRepository<Department> _deptRepo;

    public DepartmentsController(IRepository<Department> deptRepo)
    {
        _deptRepo = deptRepo;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var depts = await _deptRepo.GetAllAsync(ct);
        return Ok(depts.Select(d => new DepartmentDto(d.Id, d.Name, d.HeadId, d.ParentDepartmentId)).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var dept = await _deptRepo.GetByIdAsync(id, ct);
        return dept is not null ? Ok(new DepartmentDto(dept.Id, dept.Name, dept.HeadId, dept.ParentDepartmentId)) : NotFound();
    }
}
