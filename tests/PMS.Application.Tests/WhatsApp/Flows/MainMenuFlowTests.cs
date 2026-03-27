using Microsoft.Extensions.Logging.Abstractions;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Conversations.Flows;

namespace PMS.Application.Tests.WhatsApp.Flows;

public class MainMenuFlowTests
{
    private readonly MainMenuFlow _flow = new(NullLogger<MainMenuFlow>.Instance);

    private ConversationContext CreateContext(string? flowState = null)
        => new(Guid.NewGuid(), "+27123456789", "main-menu", flowState);

    /// <summary>
    /// [WA-MENU] Default input shows buttons with three options
    /// </summary>
    [Fact]
    public async Task WA_MENU_Default_input_shows_buttons_with_three_options()
    {
        var result = await _flow.HandleAsync(CreateContext(), "", CancellationToken.None);

        Assert.Contains("Welcome back", result.Message);
        Assert.NotNull(result.Buttons);
        Assert.Equal(3, result.Buttons.Count);
        Assert.Equal("my_goals", result.Buttons[0].Id);
        Assert.Equal("my_reviews", result.Buttons[1].Id);
        Assert.Equal("my_feedback", result.Buttons[2].Id);
    }

    /// <summary>
    /// [WA-GOALS] My goals input routes to goal progress
    /// </summary>
    [Fact]
    public async Task WA_GOALS_My_goals_input_routes_to_goal_progress()
    {
        var result = await _flow.HandleAsync(CreateContext(), "my_goals", CancellationToken.None);

        Assert.Equal("goal-progress", result.NextFlowId);
    }

    /// <summary>
    /// [WA-NAV] Home input routes to main menu
    /// </summary>
    [Fact]
    public async Task WA_NAV_Home_input_routes_to_main_menu()
    {
        // "home" normalizes to "" which shows the menu again
        var result = await _flow.HandleAsync(CreateContext(), "home", CancellationToken.None);

        Assert.Contains("Welcome back", result.Message);
        Assert.NotNull(result.Buttons);
        Assert.Equal(3, result.Buttons.Count);
    }

    /// <summary>
    /// [WA-MENU] Text fallback 1 routes to goal progress
    /// </summary>
    [Fact]
    public async Task WA_MENU_Text_fallback_1_routes_to_goal_progress()
    {
        var result = await _flow.HandleAsync(CreateContext(), "1", CancellationToken.None);

        Assert.Equal("goal-progress", result.NextFlowId);
    }
}
