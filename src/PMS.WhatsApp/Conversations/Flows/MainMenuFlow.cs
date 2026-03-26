using Microsoft.Extensions.Logging;

namespace PMS.WhatsApp.Conversations.Flows;

public class MainMenuFlow : IConversationFlow
{
    private readonly ILogger<MainMenuFlow> _logger;

    public MainMenuFlow(ILogger<MainMenuFlow> logger)
    {
        _logger = logger;
    }

    public string FlowId => "main-menu";

    public Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct)
    {
        var normalized = userMessage.Trim().ToLower();

        // Universal navigation — already home, so "home" just re-shows menu
        if (normalized is "home" or "menu" or "back")
            normalized = "";

        if (!string.IsNullOrEmpty(normalized))
            _logger.LogInformation("Menu selection: {Selection} by employee {EmployeeId}", normalized, context.EmployeeId);

        var response = normalized switch
        {
            "1" or "goals" or "my_goals" => new ConversationResponse("Loading your goals...", NextFlowId: "goal-progress"),
            "2" or "reviews" or "my_reviews" => new ConversationResponse("Reviews module coming in Phase 2."),
            "3" or "feedback" or "my_feedback" => new ConversationResponse("Feedback module coming in Phase 3."),
            _ => new ConversationResponse(
                "Welcome back! What would you like to do?",
                Buttons:
                [
                    new ButtonOption("my_goals", "My Goals"),
                    new ButtonOption("my_reviews", "My Reviews"),
                    new ButtonOption("my_feedback", "Feedback")
                ])
        };

        return Task.FromResult(response);
    }
}
