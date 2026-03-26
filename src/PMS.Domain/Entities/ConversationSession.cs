using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class ConversationSession : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public string PhoneNumber { get; set; } = string.Empty;
    public SessionStatus Status { get; set; } = SessionStatus.Active;
    public string? CurrentFlowId { get; set; }
    public string? FlowState { get; set; } // JSON blob for flow-specific state
    public string? AuthToken { get; set; } // JWT for authenticated API calls
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;

    public ICollection<MessageLog> Messages { get; set; } = new List<MessageLog>();

    public bool IsExpired(TimeSpan timeout)
        => Status == SessionStatus.Active && DateTime.UtcNow - LastActivityAt > timeout;

    public void Expire()
    {
        Status = SessionStatus.Expired;
        CurrentFlowId = null;
        FlowState = null;
    }

    public void Complete()
    {
        Status = SessionStatus.Completed;
        CurrentFlowId = null;
        FlowState = null;
    }

    public void RecordActivity()
    {
        LastActivityAt = DateTime.UtcNow;
    }
}
