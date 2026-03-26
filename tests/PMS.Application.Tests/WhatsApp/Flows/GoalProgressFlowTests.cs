using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PMS.Domain.Enums;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Conversations.Flows;
using PMS.WhatsApp.Services;

namespace PMS.Application.Tests.WhatsApp.Flows;

public class GoalProgressFlowTests
{
    private readonly PmsApiClient _pmsApi = Substitute.For<PmsApiClient>();
    private readonly GoalProgressFlow _flow;

    public GoalProgressFlowTests()
    {
        _flow = new GoalProgressFlow(_pmsApi, NullLogger<GoalProgressFlow>.Instance);
    }

    private ConversationContext CreateContext(string? flowState = null)
        => new(Guid.NewGuid(), "+27123456789", "goal-progress", flowState, "fake-token");

    [Fact]
    public async Task No_goals_returns_empty_message_with_menu_button()
    {
        _pmsApi.ListGoalsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new List<GoalListItem>());

        var result = await _flow.HandleAsync(CreateContext(), "", CancellationToken.None);

        Assert.Contains("no active goals", result.Message);
        Assert.NotNull(result.Buttons);
        Assert.Contains(result.Buttons, b => b.Id == "main_menu");
    }

    [Fact]
    public async Task Goals_returned_as_list_message_with_menu_row()
    {
        var employeeId = Guid.NewGuid();
        var goals = new List<GoalListItem>
        {
            new(Guid.NewGuid(), "Ship MVP", GoalStatus.Active, GoalType.Individual, 50, null, employeeId, "Test User", 0),
            new(Guid.NewGuid(), "Improve Testing", GoalStatus.Active, GoalType.Individual, 25, null, employeeId, "Test User", 0)
        };

        _pmsApi.ListGoalsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(goals);

        var ctx = new ConversationContext(employeeId, "+27123456789", "goal-progress", null, "fake-token");
        var result = await _flow.HandleAsync(ctx, "", CancellationToken.None);

        Assert.NotNull(result.ListMessage);
        Assert.Equal("View Goals", result.ListMessage.ButtonLabel);
        var rows = result.ListMessage.Sections[0].Rows;
        // 2 goals + 1 Main Menu row
        Assert.Equal(3, rows.Count);
        Assert.Equal("Main Menu", rows[^1].Title);
    }

    [Fact]
    public async Task Goal_guid_input_routes_to_goal_detail_with_flow_state()
    {
        var goalId = Guid.NewGuid();

        var result = await _flow.HandleAsync(CreateContext(), goalId.ToString(), CancellationToken.None);

        Assert.Equal("goal-detail", result.NextFlowId);
        Assert.Equal(goalId.ToString(), result.FlowState);
    }

    [Fact]
    public async Task Home_routes_to_main_menu()
    {
        var result = await _flow.HandleAsync(CreateContext(), "home", CancellationToken.None);

        Assert.Equal("main-menu", result.NextFlowId);
    }

    [Fact]
    public async Task Main_menu_text_routes_to_main_menu()
    {
        var result = await _flow.HandleAsync(CreateContext(), "main_menu", CancellationToken.None);

        Assert.Equal("main-menu", result.NextFlowId);
    }
}
