using Microsoft.Extensions.Logging.Abstractions;
using PMS.Application.Goals.Commands;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;
using NSubstitute;

namespace PMS.Application.Tests.Goals;

public class UpdateGoalProgressCommandTests
{
    private readonly IRepository<Goal> _goalRepo = Substitute.For<IRepository<Goal>>();

    /// <summary>
    /// [G4] Manual progress slider persists
    /// </summary>
    [Fact]
    public async Task G4_Updates_manual_progress()
    {
        var goal = new Goal { Title = "Test", EmployeeId = Guid.NewGuid() };
        _goalRepo.GetByIdAsync(goal.Id, Arg.Any<CancellationToken>(), Arg.Any<System.Linq.Expressions.Expression<Func<Goal, object>>[]>())
            .Returns(goal);

        var handler = new UpdateGoalProgressCommandHandler(_goalRepo, NullLogger<UpdateGoalProgressCommandHandler>.Instance);
        await handler.Handle(new UpdateGoalProgressCommand { GoalId = goal.Id, ManualProgress = 75 }, CancellationToken.None);

        Assert.Equal(75, goal.ManualProgress);
        await _goalRepo.Received(1).UpdateAsync(goal, Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// [G4] KR progress update flows through
    /// </summary>
    [Fact]
    public async Task G4_Updates_key_result_current_value()
    {
        var goal = new Goal { Title = "Test", EmployeeId = Guid.NewGuid() };
        var kr = new KeyResult { Title = "KR1", TargetValue = 100, CurrentValue = 0, GoalId = goal.Id };
        goal.KeyResults.Add(kr);
        _goalRepo.GetByIdAsync(goal.Id, Arg.Any<CancellationToken>(), Arg.Any<System.Linq.Expressions.Expression<Func<Goal, object>>[]>())
            .Returns(goal);

        var handler = new UpdateGoalProgressCommandHandler(_goalRepo, NullLogger<UpdateGoalProgressCommandHandler>.Instance);
        await handler.Handle(new UpdateGoalProgressCommand
        {
            GoalId = goal.Id,
            KeyResultUpdates = [new KeyResultProgressUpdate(kr.Id, 60)]
        }, CancellationToken.None);

        Assert.Equal(60, kr.CurrentValue);
    }

    /// <summary>
    /// [INTERNAL] Boolean KR value clamped to 0 or 1 on update
    /// </summary>
    [Fact]
    public async Task Update_progress_clamps_boolean_kr_to_0_or_1()
    {
        var goal = new Goal { Title = "Bool Goal", EmployeeId = Guid.NewGuid() };
        var kr = new KeyResult
        {
            Title = "Done",
            Unit = PMS.Domain.Enums.KeyResultUnit.Boolean,
            TargetValue = 1,
            CurrentValue = 0,
            GoalId = goal.Id
        };
        goal.KeyResults.Add(kr);
        _goalRepo.GetByIdAsync(goal.Id, Arg.Any<CancellationToken>(), Arg.Any<System.Linq.Expressions.Expression<Func<Goal, object>>[]>())
            .Returns(goal);

        var handler = new UpdateGoalProgressCommandHandler(_goalRepo, NullLogger<UpdateGoalProgressCommandHandler>.Instance);
        await handler.Handle(new UpdateGoalProgressCommand
        {
            GoalId = goal.Id,
            KeyResultUpdates = [new KeyResultProgressUpdate(kr.Id, 5)]
        }, CancellationToken.None);

        Assert.Equal(1, kr.CurrentValue);
    }
}
