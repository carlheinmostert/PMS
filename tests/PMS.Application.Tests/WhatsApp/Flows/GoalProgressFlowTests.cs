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

    /// <summary>
    /// [WA-GOALS] No goals returns empty message with menu button
    /// </summary>
    [Fact]
    public async Task WA_GOALS_No_goals_returns_empty_message()
    {
        _pmsApi.ListGoalsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new List<GoalListItem>());

        var result = await _flow.HandleAsync(CreateContext(), "", CancellationToken.None);

        Assert.Contains("no active goals", result.Message);
        Assert.NotNull(result.Buttons);
        Assert.Contains(result.Buttons, b => b.Id == "main_menu");
    }

    /// <summary>
    /// [WA-GOALS] Goals returned as list message with menu row
    /// </summary>
    [Fact]
    public async Task WA_GOALS_Returns_list_message_with_menu_row()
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

    /// <summary>
    /// [WA-DETAIL] Goal guid routes to goal detail with flow state
    /// </summary>
    [Fact]
    public async Task WA_DETAIL_Goal_guid_routes_to_detail()
    {
        var goalId = Guid.NewGuid();

        var result = await _flow.HandleAsync(CreateContext(), goalId.ToString(), CancellationToken.None);

        Assert.Equal("goal-detail", result.NextFlowId);
        Assert.Equal(goalId.ToString(), result.FlowState);
    }

    /// <summary>
    /// [WA-NAV] Home routes to main menu
    /// </summary>
    [Fact]
    public async Task WA_NAV_Home_routes_to_main_menu()
    {
        var result = await _flow.HandleAsync(CreateContext(), "home", CancellationToken.None);

        Assert.Equal("main-menu", result.NextFlowId);
    }

    /// <summary>
    /// [WA-NAV] Main menu text routes to main menu
    /// </summary>
    [Fact]
    public async Task WA_NAV_Main_menu_text_routes_to_main_menu()
    {
        var result = await _flow.HandleAsync(CreateContext(), "main_menu", CancellationToken.None);

        Assert.Equal("main-menu", result.NextFlowId);
    }
}
