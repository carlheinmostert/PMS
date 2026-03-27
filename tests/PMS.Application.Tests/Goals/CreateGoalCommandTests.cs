using Microsoft.Extensions.Logging.Abstractions;
using PMS.Application.Goals.Commands;
using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;
using NSubstitute;

namespace PMS.Application.Tests.Goals;

public class CreateGoalCommandTests
{
    private readonly IRepository<Goal> _goalRepo = Substitute.For<IRepository<Goal>>();
    private readonly IRepository<Employee> _empRepo = Substitute.For<IRepository<Employee>>();

    /// <summary>
    /// [G2] Create new goal with key results via command
    /// </summary>
    [Fact]
    public async Task G2_Creates_goal_with_key_results()
    {
        var employeeId = Guid.NewGuid();
        _empRepo.GetByIdAsync(employeeId).Returns(new Employee { FirstName = "A", LastName = "B", Email = "a@b.com" });
        _goalRepo.AddAsync(Arg.Any<Goal>()).Returns(ci => ci.Arg<Goal>());

        var handler = new CreateGoalCommandHandler(_goalRepo, _empRepo, NullLogger<CreateGoalCommandHandler>.Instance);
        var command = new CreateGoalCommand
        {
            EmployeeId = employeeId,
            Title = "Ship MVP",
            Type = GoalType.Individual,
            KeyResults = [
                new CreateKeyResultDto { Title = "Complete Phase 1", TargetValue = 100 }
            ]
        };

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Ship MVP", result.Title);
        await _goalRepo.Received(1).AddAsync(Arg.Is<Goal>(g => g.KeyResults.Count == 1));
    }

    /// <summary>
    /// [A3] Missing employee returns error on goal create
    /// </summary>
    [Fact]
    public async Task A3_Throws_when_employee_not_found()
    {
        _empRepo.GetByIdAsync(Arg.Any<Guid>()).Returns((Employee?)null);
        var handler = new CreateGoalCommandHandler(_goalRepo, _empRepo, NullLogger<CreateGoalCommandHandler>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CreateGoalCommand
            {
                EmployeeId = Guid.NewGuid(),
                Title = "Test"
            }, CancellationToken.None));
    }

    /// <summary>
    /// [INTERNAL] Boolean KR target clamped to 1 on create
    /// </summary>
    [Fact]
    public async Task Create_goal_forces_boolean_kr_target_to_1()
    {
        var employeeId = Guid.NewGuid();
        _empRepo.GetByIdAsync(employeeId).Returns(new Employee { FirstName = "A", LastName = "B", Email = "a@b.com" });

        Goal? savedGoal = null;
        _goalRepo.AddAsync(Arg.Any<Goal>()).Returns(ci =>
        {
            savedGoal = ci.Arg<Goal>();
            return savedGoal;
        });

        var handler = new CreateGoalCommandHandler(_goalRepo, _empRepo, NullLogger<CreateGoalCommandHandler>.Instance);
        var command = new CreateGoalCommand
        {
            EmployeeId = employeeId,
            Title = "Boolean Goal",
            KeyResults = [
                new CreateKeyResultDto { Title = "Complete task", Unit = KeyResultUnit.Boolean, TargetValue = 10 }
            ]
        };

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(savedGoal);
        var kr = savedGoal!.KeyResults.Single();
        Assert.Equal(1, kr.TargetValue);
        Assert.Equal(KeyResultUnit.Boolean, kr.Unit);
    }
}
