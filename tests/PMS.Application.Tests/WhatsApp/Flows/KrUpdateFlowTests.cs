using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PMS.Domain.Enums;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Conversations.Flows;
using PMS.WhatsApp.Services;

namespace PMS.Application.Tests.WhatsApp.Flows;

public class KrUpdateFlowTests
{
    private readonly PmsApiClient _pmsApi = Substitute.For<PmsApiClient>();
    private readonly KrUpdateFlow _flow;
    private readonly Guid _goalId = Guid.NewGuid();
    private readonly Guid _krId = Guid.NewGuid();
    private readonly Guid _employeeId = Guid.NewGuid();

    public KrUpdateFlowTests()
    {
        _flow = new KrUpdateFlow(_pmsApi, NullLogger<KrUpdateFlow>.Instance);
    }

    private ConversationContext CreateContext(string? flowState = null)
        => new(_employeeId, "+27123456789", "goal-update-kr", flowState ?? _goalId.ToString(), "fake-token");

    /// <summary>
    /// [WA-UPDATE-KR] Empty input shows KR list
    /// </summary>
    [Fact]
    public async Task WA_UPDATE_KR_Empty_input_shows_kr_list()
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

    /// <summary>
    /// [WA-UPDATE-KR] KR guid transitions to value entry
    /// </summary>
    [Fact]
    public async Task WA_UPDATE_KR_Guid_transitions_to_value_entry()
    {
        var result = await _flow.HandleAsync(CreateContext(), _krId.ToString(), CancellationToken.None);

        Assert.Equal("goal-update-kr", result.NextFlowId);
        Assert.Equal($"{_goalId}|{_krId}", result.FlowState);
    }

    /// <summary>
    /// [WA-UPDATE-KR] Boolean KR shows yes/no buttons
    /// </summary>
    [Fact]
    public async Task WA_UPDATE_KR_Boolean_kr_shows_yes_no_buttons()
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

    /// <summary>
    /// [WA-UPDATE-KR] Valid number updates KR and returns to goal detail
    /// </summary>
    [Fact]
    public async Task WA_UPDATE_KR_Valid_number_updates_and_returns()
    {
        SetupGoalWithKr(_goalId, _krId, "Ship MVP", "Complete Phase 1", KeyResultUnit.Percentage);

        _pmsApi.UpdateGoalProgressAsync(Arg.Any<string>(), _goalId, Arg.Any<GoalProgressUpdate>(), Arg.Any<CancellationToken>())
            .Returns(true);

        var flowState = $"{_goalId}|{_krId}";
        var result = await _flow.HandleAsync(CreateContext(flowState), "75", CancellationToken.None);

        Assert.Contains("75", result.Message);
        Assert.Equal("goal-detail", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    /// <summary>
    /// [WA-NAV] Cancel returns to goal detail
    /// </summary>
    [Fact]
    public async Task WA_NAV_Cancel_returns_to_goal_detail()
    {
        var flowState = $"{_goalId}|{_krId}";
        var result = await _flow.HandleAsync(CreateContext(flowState), "cancel", CancellationToken.None);

        Assert.Equal("goal-detail", result.NextFlowId);
        Assert.Equal(_goalId.ToString(), result.FlowState);
    }

    private void SetupGoalWithKr(Guid goalId, Guid krId, string goalTitle, string krTitle, KeyResultUnit unit)
    {
        var keyResults = new List<KeyResultItem>
        {
            new(krId, krTitle, unit, KeyResultStatus.OnTrack,
                unit == KeyResultUnit.Boolean ? 1 : 100, 0, 0)
        };

        var goal = new GoalDetail(
            goalId, goalTitle, null, GoalStatus.Active, GoalType.Individual,
            100, 0, null, _employeeId, "Test User", keyResults);

        _pmsApi.GetGoalAsync(Arg.Any<string>(), goalId, Arg.Any<CancellationToken>())
            .Returns(goal);
    }
}
