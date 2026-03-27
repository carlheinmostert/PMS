using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Jobs;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Tests.Jobs;

public class SessionExpiryJobTests : IDisposable
{
    private readonly PmsDbContext _db;

    public SessionExpiryJobTests()
    {
        var options = new DbContextOptionsBuilder<PmsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _db = new PmsDbContext(options);
    }

    public void Dispose() => _db.Dispose();

    /// <summary>
    /// [WS2] Expires sessions inactive for 30 minutes
    /// </summary>
    [Fact]
    public async Task WS2_Expires_sessions_inactive_for_30_minutes()
    {
        var session = new ConversationSession
        {
            EmployeeId = Guid.NewGuid(),
            PhoneNumber = "+27821234567",
            Status = SessionStatus.Active,
            LastActivityAt = DateTime.UtcNow.AddMinutes(-35),
            CurrentFlowId = "main-menu"
        };
        _db.ConversationSessions.Add(session);
        await _db.SaveChangesAsync();

        var job = new SessionExpiryJob(_db, NullLogger<SessionExpiryJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var updated = await _db.ConversationSessions.FindAsync(session.Id);
        Assert.Equal(SessionStatus.Expired, updated!.Status);
        Assert.Null(updated.CurrentFlowId);
    }

    /// <summary>
    /// [WS2] Does not expire recently active sessions
    /// </summary>
    [Fact]
    public async Task WS2_Does_not_expire_recently_active_sessions()
    {
        var session = new ConversationSession
        {
            EmployeeId = Guid.NewGuid(),
            PhoneNumber = "+27829876543",
            Status = SessionStatus.Active,
            LastActivityAt = DateTime.UtcNow.AddMinutes(-10)
        };
        _db.ConversationSessions.Add(session);
        await _db.SaveChangesAsync();

        var job = new SessionExpiryJob(_db, NullLogger<SessionExpiryJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var updated = await _db.ConversationSessions.FindAsync(session.Id);
        Assert.Equal(SessionStatus.Active, updated!.Status);
    }

    /// <summary>
    /// [WS2] Does not expire already completed sessions
    /// </summary>
    [Fact]
    public async Task WS2_Does_not_expire_already_completed_sessions()
    {
        var session = new ConversationSession
        {
            EmployeeId = Guid.NewGuid(),
            PhoneNumber = "+27821112222",
            Status = SessionStatus.Completed,
            LastActivityAt = DateTime.UtcNow.AddMinutes(-60)
        };
        _db.ConversationSessions.Add(session);
        await _db.SaveChangesAsync();

        var job = new SessionExpiryJob(_db, NullLogger<SessionExpiryJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var updated = await _db.ConversationSessions.FindAsync(session.Id);
        Assert.Equal(SessionStatus.Completed, updated!.Status);
    }
}
