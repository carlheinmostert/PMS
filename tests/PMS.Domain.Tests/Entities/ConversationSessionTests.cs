using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Domain.Tests.Entities;

public class ConversationSessionTests
{
    /// <summary>
    /// [WS1] New WhatsApp session defaults to Active status
    /// </summary>
    [Fact]
    public void WS1_New_session_defaults_to_Active()
    {
        var session = new ConversationSession();
        Assert.Equal(SessionStatus.Active, session.Status);
    }

    /// <summary>
    /// [WS2] Session expires after inactivity timeout
    /// </summary>
    [Fact]
    public void WS2_IsExpired_returns_true_after_timeout()
    {
        var session = new ConversationSession
        {
            LastActivityAt = DateTime.UtcNow.AddMinutes(-31)
        };
        Assert.True(session.IsExpired(TimeSpan.FromMinutes(30)));
    }

    /// <summary>
    /// [WS2] Active session not falsely expired within timeout
    /// </summary>
    [Fact]
    public void WS2_IsExpired_returns_false_within_timeout()
    {
        var session = new ConversationSession
        {
            LastActivityAt = DateTime.UtcNow.AddMinutes(-10)
        };
        Assert.False(session.IsExpired(TimeSpan.FromMinutes(30)));
    }

    /// <summary>
    /// [WS2] Expire sets status to Expired and clears flow
    /// </summary>
    [Fact]
    public void WS2_Expire_sets_status_and_clears_flow()
    {
        var session = new ConversationSession
        {
            CurrentFlowId = "goal-progress",
            FlowState = "{\"step\":2}"
        };
        session.Expire();

        Assert.Equal(SessionStatus.Expired, session.Status);
        Assert.Null(session.CurrentFlowId);
        Assert.Null(session.FlowState);
    }
}
