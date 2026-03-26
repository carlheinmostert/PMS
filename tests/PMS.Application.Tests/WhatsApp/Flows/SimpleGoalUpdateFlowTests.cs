using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PMS.Application.Goals.Commands;
using PMS.Application.Goals.Queries;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Conversations.Flows;

namespace PMS.Application.Tests.WhatsApp.Flows;

public class SimpleGoalUpdateFlowTests
{
    private readonly IRepository<Goal> _goalRepo = Substitute.For<IRepository<Goal>>();
    private readonly GetGoalQueryHandler _getGoal;
    private readonly UpdateGoalProgressCommandHandler _updateProgress;
    private readonly SimpleGoalUpdateFlow _flow;
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly Guid _employeeId = Guid.NewGuid();

    public SimpleGoalUpdateFlowTests()
    {
        _getGoal = new GetGoalQueryHandler(_goalRepo);
        _updateProgress = new UpdateGoalProgressCommandHandler(_goalRepo, NullLogger<UpdateGoalProgressCommandHandler>.Instance);
        _flow = new SimpleGoalUpdateFlow(_getGoal, _updateProgress, NullLogger<SimpleGoalUpdateFlow>.Instance);
    }

    private ConversationContext CreateContext()
        => new(_employeeId, "+27123456789", "goal-update-simple", _goalId.ToString());

    [Fact]
    public async Task Empty_input_shows_prompt_with_cancel_button()
    {
        SetupGoal(_goalId, "Ship MVP", 50);

        var result = await _flow.HandleAsync(CreateContext(), "", CancellationToken.None);

        Assert.Contains("Ship MVP", result.Message);
        Assert.Contains("0 to 100", result.Message);
        Assert.NotNull(result.Buttons);
        Assert.Contains(result.Buttons, b => b.Id == "cancel");
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    [Fact]
    public async Task Valid_number_updates_progress_and_returns_to_goal_detail()
    {
        SetupGoalForUpdate(_goalId, "Ship MVP", 50);

        var result = await _flow.HandleAsync(CreateContext(), "75", CancellationToken.None);

        Assert.Contains("75%", result.Message);
        Assert.Equal("goal-detail", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    [Fact]
    public async Task Invalid_input_shows_error_message()
    {
        SetupGoal(_goalId, "Ship MVP", 50);

        var result = await _flow.HandleAsync(CreateContext(), "abc", CancellationToken.None);

        Assert.Contains("number between 0 and 100", result.Message);
        Assert.NotNull(result.Buttons);
        Assert.Contains(result.Buttons, b => b.Id == "cancel");
    }

    [Fact]
    public async Task Cancel_returns_to_goal_detail_with_flow_state()
    {
        var result = await _flow.HandleAsync(CreateContext(), "cancel", CancellationToken.None);

        Assert.Equal("goal-detail", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    private void SetupGoal(Guid goalId, string title, int progress)
    {
        var goal = new Goal
        {
            Title = title,
            EmployeeId = _employeeId,
            ManualProgress = progress,
            Status = GoalStatus.Active,
            Type = GoalType.Individual,
            Employee = new Employee { FirstName = "Test", LastName = "User", Email = "test@test.com" }
        };
        typeof(Domain.Common.BaseEntity).GetProperty("Id")!.SetValue(goal, goalId);

        _goalRepo.GetByIdAsync(goalId, Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Goal, object>>[]>())
            .Returns(goal);
    }

    private void SetupGoalForUpdate(Guid goalId, string title, int progress)
    {
        var goal = new Goal
        {
            Title = title,
            EmployeeId = _employeeId,
            ManualProgress = progress,
            Status = GoalStatus.Active,
            Type = GoalType.Individual,
            Employee = new Employee { FirstName = "Test", LastName = "User", Email = "test@test.com" }
        };
        typeof(Domain.Common.BaseEntity).GetProperty("Id")!.SetValue(goal, goalId);

        _goalRepo.GetByIdAsync(goalId, Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Goal, object>>[]>())
            .Returns(goal);

        _goalRepo.UpdateAsync(Arg.Any<Goal>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }
}
