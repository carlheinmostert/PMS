using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class AuditLog : BaseEntity
{
    public AuditAction Action { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public Channel Channel { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public Guid? ChangedById { get; set; }
    public Employee? ChangedBy { get; set; }

    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
}
