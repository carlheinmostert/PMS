namespace PMS.WhatsApp.Conversations;

public interface IConversationFlow
{
    string FlowId { get; }
    Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct);
}

public record ConversationContext(Guid EmployeeId, string PhoneNumber, string? CurrentFlowId, string? FlowState, string? AuthToken = null);

public record ConversationResponse(
    string Message,
    string? NextFlowId = null,
    string? FlowState = null,
    bool EndConversation = false,
    List<ButtonOption>? Buttons = null,
    ListMessageData? ListMessage = null
);

public record ButtonOption(string Id, string Title);
public record ListSection(string Title, List<ListRow> Rows);
public record ListRow(string Id, string Title, string? Description = null);
public record ListMessageData(string ButtonLabel, List<ListSection> Sections);
