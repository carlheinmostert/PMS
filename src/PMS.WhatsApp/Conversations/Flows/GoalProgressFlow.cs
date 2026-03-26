using Microsoft.Extensions.Logging;
using PMS.Application.Goals.Queries;

namespace PMS.WhatsApp.Conversations.Flows;

public class GoalProgressFlow : IConversationFlow
{
    private readonly ListGoalsQueryHandler _listGoals;
    private readonly ILogger<GoalProgressFlow> _logger;

    public GoalProgressFlow(ListGoalsQueryHandler listGoals, ILogger<GoalProgressFlow> logger)
    {
        _listGoals = listGoals;
        _logger = logger;
    }

    public string FlowId => "goal-progress";

    public async Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct)
    {
        var normalized = userMessage.Trim().ToLower();

        // Universal navigation
        if (normalized is "home" or "menu")
            return new ConversationResponse("", NextFlowId: "main-menu");
        if (normalized is "back" or "0" or "main_menu" or "main menu")
            return new ConversationResponse("", NextFlowId: "main-menu");

        // User selected a goal from the list
        if (Guid.TryParse(normalized, out var goalId))
            return new ConversationResponse("", NextFlowId: "goal-detail", FlowState: goalId.ToString());

        var goals = await _listGoals.Handle(new ListGoalsQuery { EmployeeId = context.EmployeeId }, ct);

        _logger.LogInformation("Goals loaded: {Count} for employee {EmployeeId}", goals.Count, context.EmployeeId);

        if (goals.Count == 0)
            return new ConversationResponse(
                "You have no active goals.",
                Buttons: [new ButtonOption("main_menu", "Main Menu")]);

        var rows = goals.Select(g => new ListRow(
            Id: g.Id.ToString(),
            Title: g.Title.Length > 24 ? g.Title[..21] + "..." : g.Title,
            Description: $"{g.Progress}% complete"
        )).ToList();

        // Always add "Main Menu" as last row
        rows.Add(new ListRow("main_menu", "Main Menu"));

        return new ConversationResponse(
            "Here are your active goals. Tap to see details.",
            ListMessage: new ListMessageData("View Goals", [new ListSection("Active Goals", rows)])
        );
    }
}
