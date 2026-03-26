using Microsoft.Extensions.Logging;
using PMS.Domain.Enums;
using PMS.WhatsApp.Services;

namespace PMS.WhatsApp.Conversations.Flows;

public class GoalDetailFlow : IConversationFlow
{
    private readonly PmsApiClient _pmsApi;
    private readonly ILogger<GoalDetailFlow> _logger;

    public GoalDetailFlow(PmsApiClient pmsApi, ILogger<GoalDetailFlow> logger)
    {
        _pmsApi = pmsApi;
        _logger = logger;
    }

    public string FlowId => "goal-detail";

    public async Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct)
    {
        var normalized = userMessage.Trim().ToLower();
        _logger.LogInformation("Goal detail flow entered for employee {EmployeeId}, goal state={FlowState}", context.EmployeeId, context.FlowState);

        // Universal navigation
        if (normalized is "home" or "menu")
            return new ConversationResponse("", NextFlowId: "main-menu");
        if (normalized is "back")
            return new ConversationResponse("", NextFlowId: "goal-progress");

        // Get goal ID from flow state
        if (!Guid.TryParse(context.FlowState, out var goalId))
            return new ConversationResponse("", NextFlowId: "goal-progress");

        var token = context.AuthToken ?? "";

        // Handle actions from list
        if (normalized is "update_progress" or "update progress")
        {
            _logger.LogInformation("Action selected: update_progress for goal {GoalId}", goalId);
            // Route to simple or KR update based on goal type
            var g = await _pmsApi.GetGoalAsync(token, goalId, ct);
            var flowId = (g?.KeyResults.Count ?? 0) > 0 ? "goal-update-kr" : "goal-update-simple";
            return new ConversationResponse("", NextFlowId: flowId, FlowState: context.FlowState);
        }
        if (normalized is "back_to_goals" or "back to goals")
            return new ConversationResponse("", NextFlowId: "goal-progress");
        if (normalized is "main_menu" or "main menu")
            return new ConversationResponse("", NextFlowId: "main-menu");

        // Load goal details
        var goal = await _pmsApi.GetGoalAsync(token, goalId, ct);
        if (goal is null)
            return new ConversationResponse("Goal not found.", NextFlowId: "goal-progress");

        _logger.LogInformation("Goal loaded: {GoalId}, progress={Progress}%", goal.Id, goal.Progress);

        // Build detail message
        var msg = $"*{goal.Title}*\nProgress: {goal.Progress}%";
        if (goal.DueDate.HasValue)
            msg += $"\nDue: {goal.DueDate.Value:d MMM yyyy}";
        if (!string.IsNullOrWhiteSpace(goal.Description))
            msg += $"\n\n{goal.Description}";
        if (goal.KeyResults.Count > 0)
        {
            msg += "\n\nKey Results:";
            foreach (var kr in goal.KeyResults)
            {
                if (kr.Unit == KeyResultUnit.Boolean)
                {
                    var boolIcon = kr.CurrentValue >= 1 ? "\u2705" : "\u2B1C";
                    var boolLabel = kr.CurrentValue >= 1 ? "Complete" : "Incomplete";
                    msg += $"\n{boolIcon} {kr.Title} ({boolLabel})";
                }
                else
                {
                    var icon = kr.ProgressPercentage >= 100 ? "\u2705" : kr.ProgressPercentage > 0 ? "\uD83D\uDD04" : "\u2B1C";
                    msg += $"\n{icon} {kr.Title} ({kr.ProgressPercentage}%)";
                }
            }
        }

        // Return as List Message with actions -- preserve FlowState (goal ID)
        return new ConversationResponse(
            msg,
            ListMessage: new ListMessageData("Actions", [
                new ListSection("Actions", [
                    new ListRow("update_progress", "Update Progress", $"Current: {goal.Progress}%"),
                    new ListRow("back_to_goals", "Back to Goals"),
                    new ListRow("main_menu", "Main Menu")
                ])
            ]),
            FlowState: context.FlowState
        );
    }
}
