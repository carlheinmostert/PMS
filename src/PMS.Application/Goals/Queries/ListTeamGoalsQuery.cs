using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Queries;

public record ListTeamGoalsQuery(Guid ManagerId);

public class ListTeamGoalsQueryHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public ListTeamGoalsQueryHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task<IReadOnlyList<GoalDto>> Handle(ListTeamGoalsQuery query, CancellationToken ct = default)
    {
        var goals = await _goalRepo.FindAsync(g =>
            g.Employee != null && g.Employee.ManagerId == query.ManagerId, ct);

        return goals.Select(g => new GoalDto(
            g.Id, g.Title, g.Status, g.Type,
            g.CalculatedProgress, g.DueDate,
            g.EmployeeId, g.Employee?.FullName ?? "",
            g.KeyResults.Count
        )).ToList();
    }
}
