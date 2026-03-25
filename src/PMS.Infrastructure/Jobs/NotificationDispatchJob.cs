using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Jobs;

public class NotificationDispatchJob
{
    private readonly PmsDbContext _db;
    private readonly ILogger<NotificationDispatchJob> _logger;

    public NotificationDispatchJob(PmsDbContext db, ILogger<NotificationDispatchJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 0)] // Job handles its own retry logic via Notification.RetryCount
    public async Task ExecuteAsync(CancellationToken ct)
    {
        var pending = await _db.Notifications
            .Where(n => n.Status == NotificationStatus.Pending)
            .OrderBy(n => n.CreatedAt)
            .Take(50) // Batch size
            .ToListAsync(ct);

        foreach (var notification in pending)
        {
            try
            {
                // TODO: Dispatch via WhatsAppApiClient or email service based on notification.Channel
                notification.MarkSent();
                _logger.LogInformation("Dispatched notification {Id} via {Channel}",
                    notification.Id, notification.Channel);
            }
            catch (Exception ex)
            {
                notification.MarkFailed(ex.Message);
                _logger.LogWarning(ex, "Failed to dispatch notification {Id}", notification.Id);

                if (notification.CanRetry)
                {
                    notification.ResetForRetry();
                }
            }
        }

        await _db.SaveChangesAsync(ct);
    }
}
