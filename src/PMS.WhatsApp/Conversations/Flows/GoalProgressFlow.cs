using PMS.Application.Goals.Queries;

namespace PMS.WhatsApp.Conversations.Flows;

public class GoalProgressFlow : IConversationFlow
{
    private readonly ListGoalsQueryHandler _listGoals;

    public GoalProgressFlow(ListGoalsQueryHandler listGoals)
    {
        _listGoals = listGoals;
    }

    public string FlowId => "goal-progress";

    public async Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct)
    {
        var goals = await _listGoals.Handle(new ListGoalsQuery { EmployeeId = context.EmployeeId }, ct);

        if (goals.Count == 0)
            return new ConversationResponse("You have no active goals. Reply 0 for main menu.", NextFlowId: "main-menu");

        var msg = "Your goals:\n\n";
        for (var i = 0; i < goals.Count; i++)
            msg += $"{i + 1}. {goals[i].Title} — {goals[i].Progress}%\n";
        msg += "\nReply 0 for main menu.";

        return new ConversationResponse(msg);
    }
}
