using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Jobs;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Tests.Jobs;

public class NotificationDispatchJobTests : IDisposable
{
    private readonly PmsDbContext _db;

    public NotificationDispatchJobTests()
    {
        var options = new DbContextOptionsBuilder<PmsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _db = new PmsDbContext(options);
    }

    public void Dispose() => _db.Dispose();

    /// <summary>
    /// [NT2] Dispatches pending notifications
    /// </summary>
    [Fact]
    public async Task NT2_Dispatches_pending_notifications()
    {
        _db.Notifications.Add(new Notification
        {
            RecipientEmployeeId = Guid.NewGuid(),
            Channel = NotificationChannel.WhatsApp,
            Subject = "Test",
            MessageContent = "Hello"
        });
        await _db.SaveChangesAsync();

        var job = new NotificationDispatchJob(_db, NullLogger<NotificationDispatchJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var notification = await _db.Notifications.FirstAsync();
        Assert.Equal(NotificationStatus.Sent, notification.Status);
    }

    /// <summary>
    /// [NT2] Ignores already sent notifications
    /// </summary>
    [Fact]
    public async Task NT2_Ignores_already_sent_notifications()
    {
        var notification = new Notification
        {
            RecipientEmployeeId = Guid.NewGuid(),
            Channel = NotificationChannel.Email,
            Subject = "Already sent",
            MessageContent = "Hello"
        };
        notification.MarkSent();
        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync();

        var job = new NotificationDispatchJob(_db, NullLogger<NotificationDispatchJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var updated = await _db.Notifications.FirstAsync();
        Assert.Equal(NotificationStatus.Sent, updated.Status);
        Assert.NotNull(updated.SentAt);
    }
}
