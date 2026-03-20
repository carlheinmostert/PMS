using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Domain.Tests.Entities;

public class NotificationTests
{
    [Fact]
    public void New_notification_defaults_to_Pending()
    {
        var notification = new Notification();
        Assert.Equal(NotificationStatus.Pending, notification.Status);
    }

    [Fact]
    public void CanRetry_true_when_failed_under_max()
    {
        var notification = new Notification { Status = NotificationStatus.Failed, RetryCount = 2 };
        Assert.True(notification.CanRetry);
    }

    [Fact]
    public void CanRetry_false_when_max_retries_exceeded()
    {
        var notification = new Notification { Status = NotificationStatus.Failed, RetryCount = 3 };
        Assert.False(notification.CanRetry);
    }

    [Fact]
    public void MarkFailed_increments_retry_count()
    {
        var notification = new Notification();
        notification.MarkFailed("Timeout");
        Assert.Equal(NotificationStatus.Failed, notification.Status);
        Assert.Equal(1, notification.RetryCount);
        Assert.Equal("Timeout", notification.FailureReason);
    }

    [Fact]
    public void MarkSent_sets_status_and_timestamp()
    {
        var notification = new Notification();
        notification.MarkSent();
        Assert.Equal(NotificationStatus.Sent, notification.Status);
        Assert.NotNull(notification.SentAt);
    }
}
