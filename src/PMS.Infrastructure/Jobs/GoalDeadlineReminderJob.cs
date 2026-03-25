using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Jobs;

public class GoalDeadlineReminderJob
{
    private readonly PmsDbContext _db;
    private readonly ILogger<GoalDeadlineReminderJob> _logger;

    public GoalDeadlineReminderJob(PmsDbContext db, ILogger<GoalDeadlineReminderJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3)]
    public async Task ExecuteAsync(CancellationToken ct)
    {
        var sevenDaysFromNow = DateTime.UtcNow.Date.AddDays(7);
        var today = DateTime.UtcNow.Date;

        var goalsDueSoon = await _db.Set<Goal>()
            .Include(g => g.Employee)
            .Where(g => g.Status == GoalStatus.Active
                && g.DueDate.HasValue
                && g.DueDate.Value.Date >= today
                && g.DueDate.Value.Date <= sevenDaysFromNow)
            .ToListAsync(ct);

        var notificationsCreated = 0;

        foreach (var goal in goalsDueSoon)
        {
            // Avoid duplicate reminders: check if we already sent one today for this goal
            var alreadySent = await _db.Notifications
                .AnyAsync(n => n.RecipientEmployeeId == goal.EmployeeId
                    && n.Subject == $"Goal deadline reminder: {goal.Title}"
                    && n.CreatedAt.Date == today, ct);

            if (alreadySent) continue;

            var channel = goal.Employee!.PreferredChannel == PreferredChannel.WhatsApp
                ? NotificationChannel.WhatsApp
                : NotificationChannel.Email;

            var notification = new Notification
            {
                RecipientEmployeeId = goal.EmployeeId,
                Channel = channel,
                Subject = $"Goal deadline reminder: {goal.Title}",
                MessageContent = $"Your goal \"{goal.Title}\" is due on {goal.DueDate:dd MMM yyyy}. Current progress: {goal.CalculatedProgress}%."
            };

            _db.Notifications.Add(notification);
            notificationsCreated++;
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Goal deadline reminder job: {Count} reminders created", notificationsCreated);
    }
}
