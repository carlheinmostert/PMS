namespace PMS.WhatsApp.Conversations;

public interface IConversationFlow
{
    string FlowId { get; }
    Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct);
}

public record ConversationContext(Guid EmployeeId, string PhoneNumber, string? CurrentFlowId, string? FlowState);
public record ConversationResponse(string Message, string? NextFlowId = null, string? FlowState = null, bool EndConversation = false);
