namespace PMS.WhatsApp.Conversations.Flows;

public class MainMenuFlow : IConversationFlow
{
    public string FlowId => "main-menu";

    public Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct)
    {
        var normalized = userMessage.Trim().ToLower();

        var response = normalized switch
        {
            "1" or "goals" => new ConversationResponse("Loading your goals...", NextFlowId: "goal-progress"),
            "2" or "reviews" => new ConversationResponse("Reviews module coming in Phase 2."),
            "3" or "feedback" => new ConversationResponse("Feedback module coming in Phase 3."),
            _ => new ConversationResponse(
                "Welcome to PMS! Choose an option:\n\n" +
                "1. Goals - View and update your goals\n" +
                "2. Reviews - Check your reviews\n" +
                "3. Feedback - Give or view feedback\n\n" +
                "Reply with a number to continue.")
        };

        return Task.FromResult(response);
    }
}
