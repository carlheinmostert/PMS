using Microsoft.Extensions.Logging;
using PMS.Application.Goals.Commands;
using PMS.Application.Goals.Queries;

namespace PMS.WhatsApp.Conversations.Flows;

public class SimpleGoalUpdateFlow : IConversationFlow
{
    private readonly GetGoalQueryHandler _getGoal;
    private readonly UpdateGoalProgressCommandHandler _updateProgress;
    private readonly ILogger<SimpleGoalUpdateFlow> _logger;

    public SimpleGoalUpdateFlow(GetGoalQueryHandler getGoal, UpdateGoalProgressCommandHandler updateProgress, ILogger<SimpleGoalUpdateFlow> logger)
    {
        _getGoal = getGoal;
        _updateProgress = updateProgress;
        _logger = logger;
    }

    public string FlowId => "goal-update-simple";

    public async Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct)
    {
        var normalized = userMessage.Trim().ToLower();

        if (normalized is "home" or "menu")
            return new ConversationResponse("", NextFlowId: "main-menu");
        if (normalized is "back" or "cancel")
            return new ConversationResponse("", NextFlowId: "goal-detail", FlowState: context.FlowState);

        if (!Guid.TryParse(context.FlowState, out var goalId))
            return new ConversationResponse("", NextFlowId: "goal-progress");

        // Parse progress value
        if (int.TryParse(normalized, out var progress) && progress >= 0 && progress <= 100)
        {
            await _updateProgress.Handle(new UpdateGoalProgressCommand
            {
                GoalId = goalId,
                ManualProgress = progress
            }, ct);

            _logger.LogInformation("Progress updated to {Progress}% for goal {GoalId}", progress, goalId);

            return new ConversationResponse(
                $"Progress updated to {progress}%!",
                NextFlowId: "goal-detail",
                FlowState: context.FlowState
            );
        }

        // First entry (empty message from chaining) or invalid input — show prompt
        var goal = await _getGoal.Handle(new GetGoalQuery(goalId), ct);
        var title = goal?.Title ?? "this goal";
        var current = goal?.Progress ?? 0;

        var msg = string.IsNullOrEmpty(normalized)
            ? $"What's the new progress for *{title}*?\nCurrent: {current}%\n\nReply with a number from 0 to 100."
            : "Please enter a number between 0 and 100.";

        return new ConversationResponse(
            msg,
            Buttons: [new ButtonOption("cancel", "Cancel")],
            FlowState: context.FlowState
        );
    }
}
