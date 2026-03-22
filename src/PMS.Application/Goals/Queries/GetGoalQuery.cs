using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Queries;

public record GetGoalQuery(Guid GoalId);

public class GetGoalQueryHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public GetGoalQueryHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task<GoalDetailDto?> Handle(GetGoalQuery query, CancellationToken ct = default)
    {
        var goal = await _goalRepo.GetByIdAsync(query.GoalId, ct,
            g => g.KeyResults,
            g => g.Employee!,
            g => g.ParentGoal!,
            g => g.ChildGoals);
        if (goal is null) return null;

        return new GoalDetailDto(
            goal.Id, goal.Title, goal.Description, goal.Status, goal.Type,
            goal.Weight, goal.CalculatedProgress, goal.DueDate,
            goal.EmployeeId, goal.Employee?.FullName ?? "",
            goal.KeyResults.Select(kr => new KeyResultDto(
                kr.Id, kr.Title, kr.Unit, kr.Status, kr.TargetValue, kr.CurrentValue, kr.ProgressPercentage
            )).ToList(),
            goal.ParentGoalId,
            goal.ParentGoal?.Title,
            goal.ChildGoals.Select(cg => new GoalSummaryDto(cg.Id, cg.Title, cg.Status.ToString())).ToList()
        );
    }
}
