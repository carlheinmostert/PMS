namespace PMS.WhatsApp.Conversations;

public class ConversationEngine
{
    private readonly Dictionary<string, IConversationFlow> _flows;

    public ConversationEngine(IEnumerable<IConversationFlow> flows)
    {
        _flows = flows.ToDictionary(f => f.FlowId);
    }

    public async Task<ConversationResponse> ProcessAsync(ConversationContext context, string userMessage, CancellationToken ct)
    {
        var flowId = context.CurrentFlowId ?? "main-menu";
        if (!_flows.TryGetValue(flowId, out var flow))
            flow = _flows["main-menu"];

        return await flow.HandleAsync(context, userMessage, ct);
    }
}
