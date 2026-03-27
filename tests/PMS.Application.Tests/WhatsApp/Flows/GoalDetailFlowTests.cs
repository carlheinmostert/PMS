using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PMS.Domain.Enums;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Conversations.Flows;
using PMS.WhatsApp.Services;

namespace PMS.Application.Tests.WhatsApp.Flows;

public class GoalDetailFlowTests
{
    private readonly PmsApiClient _pmsApi = Substitute.For<PmsApiClient>();
    private readonly GoalDetailFlow _flow;
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly Guid _employeeId = Guid.NewGuid();

    public GoalDetailFlowTests()
    {
        _flow = new GoalDetailFlow(_pmsApi, NullLogger<GoalDetailFlow>.Instance);
    }

    private ConversationContext CreateContext(string? flowState = null)
        => new(_employeeId, "+27123456789", "goal-detail", flowState ?? _goalId.ToString(), "fake-token");

    /// <summary>
    /// [WA-DETAIL] Shows goal details with actions list
    /// </summary>
    [Fact]
    public async Task WA_DETAIL_Shows_goal_details_with_actions_list()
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

    /// <summary>
    /// [WA-UPDATE-SIMPLE] Routes from no-KR goal to simple update
    /// </summary>
    [Fact]
    public async Task WA_UPDATE_SIMPLE_Routes_from_no_kr_goal()
    {
        SetupGoal(_goalId, "Ship MVP", 50, hasKeyResults: false);

        var result = await _flow.HandleAsync(CreateContext(), "update_progress", CancellationToken.None);

        Assert.Equal("goal-update-simple", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    /// <summary>
    /// [WA-UPDATE-KR] Routes from KR goal to KR update
    /// </summary>
    [Fact]
    public async Task WA_UPDATE_KR_Routes_from_kr_goal()
    {
        SetupGoal(_goalId, "Ship MVP", 50, hasKeyResults: true);

        var result = await _flow.HandleAsync(CreateContext(), "update_progress", CancellationToken.None);

        Assert.Equal("goal-update-kr", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    /// <summary>
    /// [WA-NAV] Back to goals routes to goal progress
    /// </summary>
    [Fact]
    public async Task WA_NAV_Back_to_goals_routes_to_goal_progress()
    {
        var result = await _flow.HandleAsync(CreateContext(), "back_to_goals", CancellationToken.None);

        Assert.Equal("goal-progress", result.NextFlowId);
    }

    /// <summary>
    /// [INTERNAL] Goal detail flow preserves flow state
    /// </summary>
    [Fact]
    public async Task Preserves_flow_state_in_response()
    {
        SetupGoal(_goalId, "Ship MVP", 50, hasKeyResults: false);

        var result = await _flow.HandleAsync(CreateContext(), "", CancellationToken.None);

        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    private void SetupGoal(Guid goalId, string title, int progress, bool hasKeyResults)
    {
        var keyResults = new List<KeyResultItem>();
        if (hasKeyResults)
        {
            keyResults.Add(new KeyResultItem(
                Guid.NewGuid(), "Complete Phase 1", KeyResultUnit.Percentage, KeyResultStatus.OnTrack,
                100, 50, 50));
        }

        var goal = new GoalDetail(
            goalId, title, "Test description", GoalStatus.Active, GoalType.Individual,
            100, progress, new DateTime(2026, 12, 31), _employeeId, "Test User", keyResults);

        _pmsApi.GetGoalAsync(Arg.Any<string>(), goalId, Arg.Any<CancellationToken>())
            .Returns(goal);
    }
}
