using Microsoft.AspNetCore.Mvc;
using PMS.Application.Common;
using PMS.Application.Goals.Commands;
using PMS.Application.Goals.DTOs;
using PMS.Application.Goals.Queries;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class GoalsController : ControllerBase
{
    private readonly CreateGoalCommandHandler _createHandler;
    private readonly GetGoalQueryHandler _getHandler;
    private readonly ListGoalsQueryHandler _listHandler;
    private readonly UpdateGoalCommandHandler _updateHandler;
    private readonly UpdateGoalProgressCommandHandler _progressHandler;
    private readonly DeleteGoalCommandHandler _deleteHandler;
    private readonly ICurrentUserService _currentUser;
    private readonly IRepository<Employee> _empRepo;
    private readonly ILogger<GoalsController> _logger;

    public GoalsController(
        CreateGoalCommandHandler createHandler,
        GetGoalQueryHandler getHandler,
        ListGoalsQueryHandler listHandler,
        UpdateGoalCommandHandler updateHandler,
        UpdateGoalProgressCommandHandler progressHandler,
        DeleteGoalCommandHandler deleteHandler,
        ICurrentUserService currentUser,
        IRepository<Employee> empRepo,
        ILogger<GoalsController> logger)
    {
        _createHandler = createHandler;
        _getHandler = getHandler;
        _listHandler = listHandler;
        _updateHandler = updateHandler;
        _progressHandler = progressHandler;
        _deleteHandler = deleteHandler;
        _currentUser = currentUser;
        _empRepo = empRepo;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(typeof(GoalDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateGoalCommand command, CancellationToken ct)
    {
        var result = await _createHandler.Handle(command, ct);
        _logger.LogInformation("Goal created: {GoalId} for employee {EmployeeId}", result.Id, command.EmployeeId);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GoalDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _getHandler.Handle(new GetGoalQuery(id), ct);
        return result is not null ? Ok(result) : NotFound();
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<GoalDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] ListGoalsQuery query, CancellationToken ct)
    {
        var userId = _currentUser.EmployeeId;

        // No authenticated user -- return empty
        if (userId == Guid.Empty)
            return Ok(Array.Empty<GoalDto>());

        var employee = await _empRepo.GetByIdAsync(userId, ct);
        if (employee is null)
            return Ok(Array.Empty<GoalDto>());

        var role = employee.Role;

        if (role.HasFlag(Role.HRAdmin) || role.HasFlag(Role.Executive))
        {
            _logger.LogInformation("Goals list: full access for {Role} user {UserId}", role, userId);
        }
        else if (role.HasFlag(Role.DepartmentHead) && employee.DepartmentId.HasValue)
        {
            query.DepartmentId = employee.DepartmentId;
        }
        else if (role.HasFlag(Role.Manager))
        {
            var reports = await _empRepo.FindAsync(e => e.ManagerId == userId, ct);
            var ids = reports.Select(e => e.Id).ToList();
            ids.Add(userId);
            query.EmployeeIds = ids;
        }
        else
        {
            query.EmployeeId = userId;
        }

        var result = await _listHandler.Handle(query, ct);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateGoalCommand command, CancellationToken ct)
    {
        await _updateHandler.Handle(command with { GoalId = id }, ct);
        _logger.LogInformation("Goal updated: {GoalId}", id);
        return NoContent();
    }

    [HttpPut("{id:guid}/progress")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateProgress(Guid id, [FromBody] UpdateGoalProgressCommand command, CancellationToken ct)
    {
        await _progressHandler.Handle(command with { GoalId = id }, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _deleteHandler.Handle(new DeleteGoalCommand(id), ct);
        _logger.LogInformation("Goal deleted: {GoalId}", id);
        return NoContent();
    }
}
