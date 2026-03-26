using Microsoft.AspNetCore.Mvc;
using PMS.Application.Common;
using PMS.Application.Organogram;
using PMS.Domain.Enums;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class OrganogramController : ControllerBase
{
    private readonly GetOrganogramQueryHandler _handler;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<OrganogramController> _logger;

    public OrganogramController(GetOrganogramQueryHandler handler, ICurrentUserService currentUser, ILogger<OrganogramController> logger)
    {
        _handler = handler;
        _currentUser = currentUser;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrganogramNodeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrganogramNodeDto>>> Get(CancellationToken ct)
    {
        var role = _currentUser.Role;
        Guid? forEmployeeId = null;

        // Employee role: scope to own subtree only
        if (!role.HasFlag(Role.Manager) && !role.HasFlag(Role.DepartmentHead) &&
            !role.HasFlag(Role.HRAdmin) && !role.HasFlag(Role.Executive))
        {
            forEmployeeId = _currentUser.EmployeeId;
        }

        _logger.LogInformation("Organogram loaded, scope={Scope}", forEmployeeId.HasValue ? "employee" : "full");

        var query = new GetOrganogramQuery(forEmployeeId, null);
        var result = await _handler.Handle(query, ct);
        return Ok(result);
    }
}
