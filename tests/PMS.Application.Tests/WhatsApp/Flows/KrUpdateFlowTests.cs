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

public class KrUpdateFlowTests
{
    private readonly IRepository<Goal> _goalRepo = Substitute.For<IRepository<Goal>>();
    private readonly GetGoalQueryHandler _getGoal;
    private readonly UpdateGoalProgressCommandHandler _updateProgress;
    private readonly KrUpdateFlow _flow;
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly Guid _krId = Guid.NewGuid();
    private readonly Guid _employeeId = Guid.NewGuid();

    public KrUpdateFlowTests()
    {
        _getGoal = new GetGoalQueryHandler(_goalRepo);
        _updateProgress = new UpdateGoalProgressCommandHandler(_goalRepo, NullLogger<UpdateGoalProgressCommandHandler>.Instance);
        _flow = new KrUpdateFlow(_getGoal, _updateProgress, NullLogger<KrUpdateFlow>.Instance);
    }

    private ConversationContext CreateContext(string? flowState = null)
        => new(_employeeId, "+27123456789", "goal-update-kr", flowState ?? _goalId.ToString());

    [Fact]
    public async Task Empty_input_shows_kr_list()
    {
        SetupGoalWithKr(_goalId, _krId, "Ship MVP", "Complete Phase 1", KeyResultUnit.Percentage);

        var result = await _flow.HandleAsync(CreateContext(), "", CancellationToken.None);

        Assert.NotNull(result.ListMessage);
        Assert.Equal("Key Results", result.ListMessage.ButtonLabel);
        var rows = result.ListMessage.Sections[0].Rows;
        Assert.Contains(rows, r => r.Id == _krId.ToString());
        Assert.Contains(rows, r => r.Id == "cancel");
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    [Fact]
    public async Task Kr_guid_input_transitions_to_value_entry()
    {
        var result = await _flow.HandleAsync(CreateContext(), _krId.ToString(), CancellationToken.None);

        Assert.Equal("goal-update-kr", result.NextFlowId);
        Assert.Equal($"{_goalId}|{_krId}", result.FlowState);
    }

    [Fact]
    public async Task Boolean_kr_shows_yes_no_buttons()
    {
        SetupGoalWithKr(_goalId, _krId, "Ship MVP", "Launch complete", KeyResultUnit.Boolean);

        var flowState = $"{_goalId}|{_krId}";
        var result = await _flow.HandleAsync(CreateContext(flowState), "", CancellationToken.None);

        Assert.Contains("complete?", result.Message);
        Assert.NotNull(result.Buttons);
        Assert.Contains(result.Buttons, b => b.Id == "yes_complete");
        Assert.Contains(result.Buttons, b => b.Id == "no_incomplete");
        Assert.Contains(result.Buttons, b => b.Id == "cancel");
        Assert.Equal(flowState, result.FlowState);
    }

    [Fact]
    public async Task Valid_number_updates_kr_and_returns_to_goal_detail()
    {
        SetupGoalWithKr(_goalId, _krId, "Ship MVP", "Complete Phase 1", KeyResultUnit.Percentage, setupForUpdate: true);

        var flowState = $"{_goalId}|{_krId}";
        var result = await _flow.HandleAsync(CreateContext(flowState), "75", CancellationToken.None);

        Assert.Contains("75", result.Message);
        Assert.Equal("goal-detail", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    [Fact]
    public async Task Cancel_returns_to_goal_detail()
    {
        var flowState = $"{_goalId}|{_krId}";
        var result = await _flow.HandleAsync(CreateContext(flowState), "cancel", CancellationToken.None);

        Assert.Equal("goal-detail", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    private void SetupGoalWithKr(Guid goalId, Guid krId, string goalTitle, string krTitle, KeyResultUnit unit, bool setupForUpdate = false)
    {
        var kr = new KeyResult
        {
            Title = krTitle,
            Unit = unit,
            TargetValue = unit == KeyResultUnit.Boolean ? 1 : 100,
            CurrentValue = 0,
            GoalId = goalId
        };
        typeof(Domain.Common.BaseEntity).GetProperty("Id")!.SetValue(kr, krId);

        var goal = new Goal
        {
            Title = goalTitle,
            EmployeeId = _employeeId,
            ManualProgress = 0,
            Status = GoalStatus.Active,
            Type = GoalType.Individual,
            Employee = new Employee { FirstName = "Test", LastName = "User", Email = "test@test.com" }
        };
        typeof(Domain.Common.BaseEntity).GetProperty("Id")!.SetValue(goal, goalId);
        goal.KeyResults.Add(kr);

        _goalRepo.GetByIdAsync(goalId, Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Goal, object>>[]>())
            .Returns(goal);

        if (setupForUpdate)
        {
            _goalRepo.UpdateAsync(Arg.Any<Goal>(), Arg.Any<CancellationToken>())
                .Returns(Task.CompletedTask);
        }
    }
}
