using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Commands;

public record UpdateGoalCommand
{
    public Guid GoalId { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public GoalStatus? Status { get; init; }
    public GoalType? Type { get; init; }
    public int? Weight { get; init; }
    public DateTime? DueDate { get; init; }
    public Guid? EmployeeId { get; init; }
    public bool ClearEmployee { get; init; }
}

public class UpdateGoalCommandHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public UpdateGoalCommandHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task Handle(UpdateGoalCommand command, CancellationToken ct = default)
    {
        var goal = await _goalRepo.GetByIdAsync(command.GoalId, ct)
            ?? throw new InvalidOperationException($"Goal {command.GoalId} not found");

        if (command.Title is not null) goal.Title = command.Title;
        if (command.Description is not null) goal.Description = command.Description;
        if (command.Status.HasValue) goal.Status = command.Status.Value;
        if (command.Type.HasValue) goal.Type = command.Type.Value;
        if (command.Weight.HasValue) goal.Weight = command.Weight.Value;
        if (command.DueDate.HasValue) goal.DueDate = command.DueDate.Value;
        if (command.EmployeeId.HasValue) goal.EmployeeId = command.EmployeeId.Value;

        await _goalRepo.UpdateAsync(goal, ct);
    }
}
