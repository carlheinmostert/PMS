using Microsoft.AspNetCore.Mvc;
using PMS.Application.Common;
using PMS.Application.Organogram;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class OrganogramController : ControllerBase
{
    private readonly GetOrganogramQueryHandler _handler;
    private readonly ICurrentUserService _currentUser;
    private readonly IRepository<Employee> _empRepo;
    private readonly ILogger<OrganogramController> _logger;

    public OrganogramController(
        GetOrganogramQueryHandler handler,
        ICurrentUserService currentUser,
        IRepository<Employee> empRepo,
        ILogger<OrganogramController> logger)
    {
        _handler = handler;
        _currentUser = currentUser;
        _empRepo = empRepo;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrganogramNodeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrganogramNodeDto>>> Get(CancellationToken ct)
    {
        var role = _currentUser.Role;
        Guid? forEmployeeId = null;
        Guid? forDepartmentId = null;

        if (role.HasFlag(Role.HRAdmin) || role.HasFlag(Role.Executive))
        {
            // Full org tree
            _logger.LogInformation("Organogram loaded, scope=full for {Role}", role);
        }
        else if (role.HasFlag(Role.DepartmentHead))
        {
            // Scope to own department subtree
            var caller = await _empRepo.GetByIdAsync(_currentUser.EmployeeId, ct);
            if (caller?.DepartmentId.HasValue == true)
            {
                forDepartmentId = caller.DepartmentId;
                _logger.LogInformation("Organogram loaded, scope=department {DepartmentId} for DeptHead {UserId}", forDepartmentId, _currentUser.EmployeeId);
            }
            else
            {
                forEmployeeId = _currentUser.EmployeeId;
                _logger.LogInformation("Organogram loaded, scope=employee (DeptHead without department) for {UserId}", _currentUser.EmployeeId);
            }
        }
        else if (role.HasFlag(Role.Manager))
        {
            // Manager sees full tree (same as before -- they need to see reporting lines)
            _logger.LogInformation("Organogram loaded, scope=full for Manager {UserId}", _currentUser.EmployeeId);
        }
        else
        {
            // Employee: scope to own subtree only
            forEmployeeId = _currentUser.EmployeeId;
            _logger.LogInformation("Organogram loaded, scope=employee for {UserId}", _currentUser.EmployeeId);
        }

        var query = new GetOrganogramQuery(forEmployeeId, forDepartmentId);
        var result = await _handler.Handle(query, ct);
        return Ok(result);
    }
}
