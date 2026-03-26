using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PMS.Application.Goals.DTOs;
using PMS.Application.Goals.Queries;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Conversations.Flows;

namespace PMS.Application.Tests.WhatsApp.Flows;

public class GoalDetailFlowTests
{
    private readonly IRepository<Goal> _goalRepo = Substitute.For<IRepository<Goal>>();
    private readonly GetGoalQueryHandler _getGoal;
    private readonly GoalDetailFlow _flow;
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly Guid _employeeId = Guid.NewGuid();

    public GoalDetailFlowTests()
    {
        _getGoal = new GetGoalQueryHandler(_goalRepo);
        _flow = new GoalDetailFlow(_getGoal, NullLogger<GoalDetailFlow>.Instance);
    }

    private ConversationContext CreateContext(string? flowState = null)
        => new(_employeeId, "+27123456789", "goal-detail", flowState ?? _goalId.ToString());

    [Fact]
    public async Task Shows_goal_details_with_actions_list()
    {
        SetupGoal(_goalId, "Ship MVP", 50, hasKeyResults: false);

        var result = await _flow.HandleAsync(CreateContext(), "", CancellationToken.None);

        Assert.Contains("Ship MVP", result.Message);
        Assert.Contains("50%", result.Message);
        Assert.NotNull(result.ListMessage);
        var rows = result.ListMessage.Sections[0].Rows;
        Assert.Contains(rows, r => r.Id == "update_progress");
        Assert.Contains(rows, r => r.Id == "back_to_goals");
        Assert.Contains(rows, r => r.Id == "main_menu");
    }

    [Fact]
    public async Task Update_progress_routes_to_simple_update_for_no_kr_goal()
    {
        SetupGoal(_goalId, "Ship MVP", 50, hasKeyResults: false);

        var result = await _flow.HandleAsync(CreateContext(), "update_progress", CancellationToken.None);

        Assert.Equal("goal-update-simple", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    [Fact]
    public async Task Update_progress_routes_to_kr_update_for_kr_goal()
    {
        SetupGoal(_goalId, "Ship MVP", 50, hasKeyResults: true);

        var result = await _flow.HandleAsync(CreateContext(), "update_progress", CancellationToken.None);

        Assert.Equal("goal-update-kr", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    [Fact]
    public async Task Back_to_goals_routes_to_goal_progress()
    {
        var result = await _flow.HandleAsync(CreateContext(), "back_to_goals", CancellationToken.None);

        Assert.Equal("goal-progress", result.NextFlowId);
    }

    [Fact]
    public async Task Preserves_flow_state_in_response()
    {
        SetupGoal(_goalId, "Ship MVP", 50, hasKeyResults: false);

        var result = await _flow.HandleAsync(CreateContext(), "", CancellationToken.None);

        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    private void SetupGoal(Guid goalId, string title, int progress, bool hasKeyResults)
    {
        var goal = new Goal
        {
            Title = title,
            Description = "Test description",
            EmployeeId = _employeeId,
            ManualProgress = progress,
            Status = GoalStatus.Active,
            Type = GoalType.Individual,
            DueDate = new DateTime(2026, 12, 31),
            Employee = new Employee { FirstName = "Test", LastName = "User", Email = "test@test.com" }
        };
        // Set the Id via reflection since it's from BaseEntity
        typeof(Domain.Common.BaseEntity).GetProperty("Id")!.SetValue(goal, goalId);

        if (hasKeyResults)
        {
            var kr = new KeyResult
            {
                Title = "Complete Phase 1",
                Unit = KeyResultUnit.Percentage,
                TargetValue = 100,
                CurrentValue = 50,
                GoalId = goalId
            };
            goal.KeyResults.Add(kr);
        }

        _goalRepo.GetByIdAsync(goalId, Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Goal, object>>[]>())
            .Returns(goal);
    }
}
