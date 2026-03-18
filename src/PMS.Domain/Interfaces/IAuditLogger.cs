using PMS.Domain.Enums;

namespace PMS.Domain.Interfaces;

public interface IAuditLogger
{
    Task LogAsync(
        AuditAction action,
        string entityType,
        Guid entityId,
        Channel channel,
        Guid? changedById,
        string? oldValues,
        string? newValues,
        CancellationToken ct = default);
}
