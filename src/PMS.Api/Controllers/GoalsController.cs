using Microsoft.AspNetCore.Mvc;
using PMS.Application.Goals.Commands;
using PMS.Application.Goals.DTOs;
using PMS.Application.Goals.Queries;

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

    public GoalsController(
        CreateGoalCommandHandler createHandler,
        GetGoalQueryHandler getHandler,
        ListGoalsQueryHandler listHandler,
        UpdateGoalCommandHandler updateHandler,
        UpdateGoalProgressCommandHandler progressHandler,
        DeleteGoalCommandHandler deleteHandler)
    {
        _createHandler = createHandler;
        _getHandler = getHandler;
        _listHandler = listHandler;
        _updateHandler = updateHandler;
        _progressHandler = progressHandler;
        _deleteHandler = deleteHandler;
    }

    [HttpPost]
    [ProducesResponseType(typeof(GoalDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateGoalCommand command, CancellationToken ct)
    {
        var result = await _createHandler.Handle(command, ct);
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
        var result = await _listHandler.Handle(query, ct);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateGoalCommand command, CancellationToken ct)
    {
        await _updateHandler.Handle(command with { GoalId = id }, ct);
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
        return NoContent();
    }
}
