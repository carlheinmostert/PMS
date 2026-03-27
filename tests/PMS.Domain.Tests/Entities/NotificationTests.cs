using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Domain.Tests.Entities;

public class NotificationTests
{
    /// <summary>
    /// [NT4] New notification defaults to Pending status
    /// </summary>
    [Fact]
    public void NT4_New_notification_defaults_to_Pending()
    {
        var notification = new Notification();
        Assert.Equal(NotificationStatus.Pending, notification.Status);
    }

    /// <summary>
    /// [NT3] Failed notification retryable under max retries
    /// </summary>
    [Fact]
    public void NT3_CanRetry_true_when_failed_under_max()
    {
        var notification = new Notification { Status = NotificationStatus.Failed, RetryCount = 2 };
        Assert.True(notification.CanRetry);
    }

    /// <summary>
    /// [NT3] Notification not retryable at max retries
    /// </summary>
    [Fact]
    public void NT3_CanRetry_false_when_max_retries_exceeded()
    {
        var notification = new Notification { Status = NotificationStatus.Failed, RetryCount = 3 };
        Assert.False(notification.CanRetry);
    }

    /// <summary>
    /// [NT3] MarkFailed increments retry counter
    /// </summary>
    [Fact]
    public void NT3_MarkFailed_increments_retry_count()
    {
        var notification = new Notification();
        notification.MarkFailed("Timeout");
        Assert.Equal(NotificationStatus.Failed, notification.Status);
        Assert.Equal(1, notification.RetryCount);
        Assert.Equal("Timeout", notification.FailureReason);
    }

    /// <summary>
    /// [NT4] MarkSent updates status to Sent with timestamp
    /// </summary>
    [Fact]
    public void NT4_MarkSent_sets_status_and_timestamp()
    {
        var notification = new Notification();
        notification.MarkSent();
        Assert.Equal(NotificationStatus.Sent, notification.Status);
        Assert.NotNull(notification.SentAt);
    }
}
