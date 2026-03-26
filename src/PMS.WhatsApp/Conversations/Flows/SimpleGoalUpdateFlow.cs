using Microsoft.Extensions.Logging;
using PMS.WhatsApp.Services;

namespace PMS.WhatsApp.Conversations.Flows;

public class SimpleGoalUpdateFlow : IConversationFlow
{
    private readonly PmsApiClient _pmsApi;
    private readonly ILogger<SimpleGoalUpdateFlow> _logger;

    public SimpleGoalUpdateFlow(PmsApiClient pmsApi, ILogger<SimpleGoalUpdateFlow> logger)
    {
        _pmsApi = pmsApi;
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

        var token = context.AuthToken ?? "";

        // Parse progress value
        // Accept both dot and comma as decimal separator (locale-independent)
        var normalizedNumber = normalized.Replace(',', '.');
        if (decimal.TryParse(normalizedNumber, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var progressDec) && progressDec >= 0 && progressDec <= 100)
        {
            var progress = (int)Math.Round(progressDec);
            await _pmsApi.UpdateGoalProgressAsync(token, goalId, new GoalProgressUpdate
            {
                ManualProgress = progress
            }, ct);

            _logger.LogInformation("Progress updated to {Progress}% for goal {GoalId}", progress, goalId);

            return new ConversationResponse(
                $"Progress updated to {progress}%!",
                NextFlowId: "goal-detail",
                FlowState: context.FlowState
            );
        }

        // First entry (empty message from chaining) or invalid input -- show prompt
        var goal = await _pmsApi.GetGoalAsync(token, goalId, ct);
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
