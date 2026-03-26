using Microsoft.Extensions.Logging;
using PMS.Application.Goals.Commands;
using PMS.Application.Goals.Queries;
using PMS.Domain.Enums;

namespace PMS.WhatsApp.Conversations.Flows;

public class KrUpdateFlow : IConversationFlow
{
    private readonly GetGoalQueryHandler _getGoal;
    private readonly UpdateGoalProgressCommandHandler _updateProgress;
    private readonly ILogger<KrUpdateFlow> _logger;

    public KrUpdateFlow(GetGoalQueryHandler getGoal, UpdateGoalProgressCommandHandler updateProgress, ILogger<KrUpdateFlow> logger)
    {
        _getGoal = getGoal;
        _updateProgress = updateProgress;
        _logger = logger;
    }

    public string FlowId => "goal-update-kr";

    public async Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct)
    {
        var normalized = userMessage.Trim().ToLower();

        if (normalized is "home" or "menu")
            return new ConversationResponse("", NextFlowId: "main-menu");
        if (normalized is "back" or "cancel")
            return new ConversationResponse("", NextFlowId: "goal-detail", FlowState: ExtractGoalId(context.FlowState));

        // FlowState is either "goalId" (selecting KR) or "goalId|krId" (entering value)
        var parts = (context.FlowState ?? "").Split('|');
        var goalIdStr = parts[0];
        var krIdStr = parts.Length > 1 ? parts[1] : null;

        if (!Guid.TryParse(goalIdStr, out var goalId))
            return new ConversationResponse("", NextFlowId: "goal-progress");

        // If we have a KR ID, we're in the value entry step
        if (krIdStr is not null && Guid.TryParse(krIdStr, out var krId))
        {
            _logger.LogInformation("KR selected: {KrId} for goal {GoalId}", krId, goalId);
            // Load KR to check unit type
            var g = await _getGoal.Handle(new GetGoalQuery(goalId), ct);
            var selectedKr = g?.KeyResults.FirstOrDefault(k => k.Id == krId);
            if (selectedKr is null)
                return await ShowKrListAsync(goalId, goalIdStr, ct);

            var isBoolean = selectedKr.Unit == KeyResultUnit.Boolean;

            // Handle boolean KR responses
            if (isBoolean)
            {
                _logger.LogInformation("Boolean KR {KrId}, response={Response}", krId, normalized);
                if (normalized is "yes" or "complete" or "yes_complete")
                {
                    await _updateProgress.Handle(new UpdateGoalProgressCommand
                    {
                        GoalId = goalId,
                        KeyResultUpdates = [new KeyResultProgressUpdate(krId, 1)]
                    }, ct);

                    var updated = await _getGoal.Handle(new GetGoalQuery(goalId), ct);
                    return new ConversationResponse(
                        $"Marked *{selectedKr.Title}* as Complete! Goal progress now {updated?.Progress ?? 0}%.",
                        NextFlowId: "goal-detail",
                        FlowState: goalIdStr
                    );
                }
                if (normalized is "no" or "incomplete" or "no_incomplete")
                {
                    await _updateProgress.Handle(new UpdateGoalProgressCommand
                    {
                        GoalId = goalId,
                        KeyResultUpdates = [new KeyResultProgressUpdate(krId, 0)]
                    }, ct);

                    var updated = await _getGoal.Handle(new GetGoalQuery(goalId), ct);
                    return new ConversationResponse(
                        $"Marked *{selectedKr.Title}* as Incomplete. Goal progress now {updated?.Progress ?? 0}%.",
                        NextFlowId: "goal-detail",
                        FlowState: goalIdStr
                    );
                }

                // First entry or invalid -- show boolean prompt with buttons
                if (!string.IsNullOrEmpty(normalized))
                {
                    return new ConversationResponse(
                        "Please select Yes or No.",
                        Buttons: [
                            new ButtonOption("yes_complete", "Yes (Complete)"),
                            new ButtonOption("no_incomplete", "No (Incomplete)"),
                            new ButtonOption("cancel", "Cancel")
                        ],
                        FlowState: context.FlowState
                    );
                }

                var status = selectedKr.CurrentValue >= 1 ? "Complete" : "Incomplete";
                return new ConversationResponse(
                    $"Is *{selectedKr.Title}* complete?\nCurrent: {status}",
                    Buttons: [
                        new ButtonOption("yes_complete", "Yes (Complete)"),
                        new ButtonOption("no_incomplete", "No (Incomplete)"),
                        new ButtonOption("cancel", "Cancel")
                    ],
                    FlowState: context.FlowState
                );
            }

            // Non-boolean KR -- numeric input
            if (decimal.TryParse(normalized, out var newValue))
            {
                await _updateProgress.Handle(new UpdateGoalProgressCommand
                {
                    GoalId = goalId,
                    KeyResultUpdates = [new KeyResultProgressUpdate(krId, newValue)]
                }, ct);

                _logger.LogInformation("KR {KrId} updated to {Value} for goal {GoalId}", krId, newValue, goalId);

                var goal = await _getGoal.Handle(new GetGoalQuery(goalId), ct);
                var kr = goal?.KeyResults.FirstOrDefault(k => k.Id == krId);

                return new ConversationResponse(
                    $"Updated *{kr?.Title ?? "key result"}* to {newValue}! Goal progress now {goal?.Progress ?? 0}%.",
                    NextFlowId: "goal-detail",
                    FlowState: goalIdStr
                );
            }

            // Invalid input -- re-prompt for this KR
            if (!string.IsNullOrEmpty(normalized))
            {
                return new ConversationResponse(
                    "Please enter a valid number.",
                    Buttons: [new ButtonOption("cancel", "Cancel")],
                    FlowState: context.FlowState
                );
            }

            // First entry for this KR -- show prompt
            return new ConversationResponse(
                $"What's the new value for *{selectedKr.Title}*?\nTarget: {selectedKr.TargetValue}\nCurrent: {selectedKr.CurrentValue}\n\nReply with a number.",
                Buttons: [new ButtonOption("cancel", "Cancel")],
                FlowState: context.FlowState
            );
        }

        // No KR ID — we're selecting a KR
        // Check if user selected a KR from the list (GUID input)
        if (Guid.TryParse(normalized, out var selectedKrId))
        {
            // Transition to value entry for this KR — chain immediately
            return new ConversationResponse(
                "",
                NextFlowId: "goal-update-kr",
                FlowState: $"{goalIdStr}|{selectedKrId}"
            );
        }

        // First entry (empty message from chaining) or invalid — show KR list
        return await ShowKrListAsync(goalId, goalIdStr, ct);
    }

    private async Task<ConversationResponse> ShowKrListAsync(Guid goalId, string goalIdStr, CancellationToken ct)
    {
        var goal = await _getGoal.Handle(new GetGoalQuery(goalId), ct);
        if (goal is null)
            return new ConversationResponse("Goal not found.", NextFlowId: "goal-progress");

        var rows = goal.KeyResults.Select(kr => new ListRow(
            kr.Id.ToString(),
            kr.Title.Length > 24 ? kr.Title[..21] + "..." : kr.Title,
            $"Current: {kr.CurrentValue} / Target: {kr.TargetValue}"
        )).ToList();

        rows.Add(new ListRow("cancel", "Cancel"));

        return new ConversationResponse(
            $"Select a key result to update for *{goal.Title}*:",
            ListMessage: new ListMessageData("Key Results", [new ListSection("Key Results", rows)]),
            FlowState: goalIdStr
        );
    }

    private static string ExtractGoalId(string? flowState)
        => (flowState ?? "").Split('|')[0];
}
