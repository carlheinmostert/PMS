using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PMS.Domain.Enums;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Conversations.Flows;
using PMS.WhatsApp.Services;

namespace PMS.Application.Tests.WhatsApp.Flows;

public class SimpleGoalUpdateFlowTests
{
    private readonly PmsApiClient _pmsApi = Substitute.For<PmsApiClient>();
    private readonly SimpleGoalUpdateFlow _flow;
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly Guid _employeeId = Guid.NewGuid();

    public SimpleGoalUpdateFlowTests()
    {
        _flow = new SimpleGoalUpdateFlow(_pmsApi, NullLogger<SimpleGoalUpdateFlow>.Instance);
    }

    private ConversationContext CreateContext()
        => new(_employeeId, "+27123456789", "goal-update-simple", _goalId.ToString(), "fake-token");

    /// <summary>
    /// [WA-UPDATE-SIMPLE] Shows prompt with cancel button
    /// </summary>
    [Fact]
    public async Task WA_UPDATE_SIMPLE_Shows_prompt_with_cancel()
    {
        SetupGoal(_goalId, "Ship MVP", 50);

        var result = await _flow.HandleAsync(CreateContext(), "", CancellationToken.None);

        Assert.Contains("Ship MVP", result.Message);
        Assert.Contains("0 to 100", result.Message);
        Assert.NotNull(result.Buttons);
        Assert.Contains(result.Buttons, b => b.Id == "cancel");
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    /// <summary>
    /// [WA-UPDATE-SIMPLE] Valid number updates progress and returns to goal detail
    /// </summary>
    [Fact]
    public async Task WA_UPDATE_SIMPLE_Valid_number_updates_progress()
    {
        _pmsApi.UpdateGoalProgressAsync(Arg.Any<string>(), _goalId, Arg.Any<GoalProgressUpdate>(), Arg.Any<CancellationToken>())
            .Returns(true);

        var result = await _flow.HandleAsync(CreateContext(), "75", CancellationToken.None);

        Assert.Contains("75%", result.Message);
        Assert.Equal("goal-detail", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    /// <summary>
    /// [WA-UPDATE-SIMPLE] Invalid input shows error message
    /// </summary>
    [Fact]
    public async Task WA_UPDATE_SIMPLE_Invalid_input_shows_error()
    {
        SetupGoal(_goalId, "Ship MVP", 50);

        var result = await _flow.HandleAsync(CreateContext(), "abc", CancellationToken.None);

        Assert.Contains("number between 0 and 100", result.Message);
        Assert.NotNull(result.Buttons);
        Assert.Contains(result.Buttons, b => b.Id == "cancel");
    }

    /// <summary>
    /// [WA-NAV] Cancel returns to goal detail with flow state
    /// </summary>
    [Fact]
    public async Task WA_NAV_Cancel_returns_to_goal_detail_with_state()
    {
        var result = await _flow.HandleAsync(CreateContext(), "cancel", CancellationToken.None);

        Assert.Equal("goal-detail", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    private void SetupGoal(Guid goalId, string title, int progress)
    {
        var goal = new GoalDetail(
            goalId, title, null, GoalStatus.Active, GoalType.Individual,
            100, progress, null, _employeeId, "Test User", []);

        _pmsApi.GetGoalAsync(Arg.Any<string>(), goalId, Arg.Any<CancellationToken>())
            .Returns(goal);
    }
}
