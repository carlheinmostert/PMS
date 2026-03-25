using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Commands;

public record UpdateGoalProgressCommand
{
    public Guid GoalId { get; init; }
    public int? ManualProgress { get; init; }
    public List<KeyResultProgressUpdate>? KeyResultUpdates { get; init; }
}

public record KeyResultProgressUpdate(Guid KeyResultId, decimal CurrentValue);

public class UpdateGoalProgressCommandHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public UpdateGoalProgressCommandHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task Handle(UpdateGoalProgressCommand command, CancellationToken ct = default)
    {
        var goal = await _goalRepo.GetByIdAsync(command.GoalId, ct, g => g.KeyResults)
            ?? throw new InvalidOperationException($"Goal {command.GoalId} not found");

        if (command.ManualProgress.HasValue)
            goal.ManualProgress = command.ManualProgress.Value;

        if (command.KeyResultUpdates is { Count: > 0 })
        {
            foreach (var update in command.KeyResultUpdates)
            {
                var kr = goal.KeyResults.FirstOrDefault(k => k.Id == update.KeyResultId)
                    ?? throw new InvalidOperationException($"KeyResult {update.KeyResultId} not found");
                kr.CurrentValue = update.CurrentValue;
            }
        }

        await _goalRepo.UpdateAsync(goal, ct);
    }
}
