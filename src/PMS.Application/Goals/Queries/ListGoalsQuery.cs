using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Queries;

public class ListGoalsQuery
{
    public Guid? EmployeeId { get; set; }
    public GoalStatus? Status { get; init; }
    public GoalType? Type { get; init; }
    public string? Search { get; init; }
    public Guid? DepartmentId { get; set; }
    public List<Guid>? EmployeeIds { get; set; }
}

public class ListGoalsQueryHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public ListGoalsQueryHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task<IReadOnlyList<GoalDto>> Handle(ListGoalsQuery query, CancellationToken ct = default)
    {
        var search = query.Search?.Trim();
        var hasSearch = !string.IsNullOrEmpty(search) && search.Length >= 2;
        var lower = hasSearch ? search!.ToLower() : "";

        var goals = await _goalRepo.FindAsync(g =>
            (!query.EmployeeId.HasValue || g.EmployeeId == query.EmployeeId) &&
            (query.EmployeeIds == null || query.EmployeeIds.Contains(g.EmployeeId)) &&
            (!query.DepartmentId.HasValue || g.Employee!.DepartmentId == query.DepartmentId) &&
            (!query.Status.HasValue || g.Status == query.Status) &&
            (!query.Type.HasValue || g.Type == query.Type) &&
            (!hasSearch || g.Title.ToLower().Contains(lower)), ct, g => g.Employee!, g => g.KeyResults);

        IEnumerable<Goal> filtered = goals;

        if (hasSearch)
            filtered = filtered.Take(20);

        return filtered.Select(g => new GoalDto(
            g.Id, g.Title, g.Status, g.Type,
            g.CalculatedProgress, g.DueDate,
            g.EmployeeId, g.Employee?.FullName ?? "",
            g.KeyResults.Count
        )).ToList();
    }
}
