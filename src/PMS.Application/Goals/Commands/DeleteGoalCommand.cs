using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Commands;

public record DeleteGoalCommand(Guid GoalId);

public class DeleteGoalCommandHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public DeleteGoalCommandHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task Handle(DeleteGoalCommand command, CancellationToken ct = default)
    {
        var goal = await _goalRepo.GetByIdAsync(command.GoalId, ct)
            ?? throw new InvalidOperationException($"Goal {command.GoalId} not found");

        await _goalRepo.DeleteAsync(goal, ct);
    }
}
