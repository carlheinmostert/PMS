using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class MessageLog : BaseEntity
{
    public MessageDirection Direction { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public Guid? SessionId { get; set; }
    public ConversationSession? Session { get; set; }
}
