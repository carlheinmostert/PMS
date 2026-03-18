using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Services;

public class AuditLogger : IAuditLogger
{
    private readonly PmsDbContext _context;

    public AuditLogger(PmsDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(AuditAction action, string entityType, Guid entityId, Channel channel,
        Guid? changedById = null, string? oldValues = null, string? newValues = null, CancellationToken ct = default)
    {
        _context.AuditLogs.Add(new AuditLog
        {
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Channel = channel,
            ChangedById = changedById,
            OldValues = oldValues,
            NewValues = newValues
        });
        await _context.SaveChangesAsync(ct);
    }
}
