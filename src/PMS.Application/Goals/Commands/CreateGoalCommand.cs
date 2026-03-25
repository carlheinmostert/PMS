using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Commands;

public class CreateGoalCommand
{
    public Guid EmployeeId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public GoalType Type { get; init; } = GoalType.Individual;
    public int Weight { get; init; } = 100;
    public DateTime? DueDate { get; init; }
    public List<CreateKeyResultDto> KeyResults { get; init; } = [];
}

public class CreateGoalCommandHandler
{
    private readonly IRepository<Goal> _goalRepo;
    private readonly IRepository<Employee> _empRepo;

    public CreateGoalCommandHandler(IRepository<Goal> goalRepo, IRepository<Employee> empRepo)
    {
        _goalRepo = goalRepo;
        _empRepo = empRepo;
    }

    public async Task<GoalDetailDto> Handle(CreateGoalCommand command, CancellationToken ct = default)
    {
        var employee = await _empRepo.GetByIdAsync(command.EmployeeId, ct)
            ?? throw new InvalidOperationException($"Employee {command.EmployeeId} not found");

        var goal = new Goal
        {
            Title = command.Title,
            Description = command.Description,
            Type = command.Type,
            Weight = command.Weight,
            DueDate = command.DueDate,
            EmployeeId = command.EmployeeId,
            Status = GoalStatus.Draft
        };

        foreach (var kr in command.KeyResults)
        {
            goal.KeyResults.Add(new KeyResult
            {
                Title = kr.Title,
                Unit = kr.Unit,
                TargetValue = kr.TargetValue,
                CurrentValue = 0,
                GoalId = goal.Id
            });
        }

        await _goalRepo.AddAsync(goal, ct);

        return new GoalDetailDto(
            goal.Id, goal.Title, goal.Description, goal.Status, goal.Type,
            goal.Weight, goal.CalculatedProgress, goal.DueDate,
            goal.EmployeeId, employee.FullName,
            goal.KeyResults.Select(kr => new KeyResultDto(
                kr.Id, kr.Title, kr.Unit, kr.Status, kr.TargetValue, kr.CurrentValue, kr.ProgressPercentage
            )).ToList()
        );
    }
}
