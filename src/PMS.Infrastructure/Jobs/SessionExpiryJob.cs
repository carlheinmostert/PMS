using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Jobs;

public class SessionExpiryJob
{
    private readonly PmsDbContext _db;
    private readonly ILogger<SessionExpiryJob> _logger;
    private static readonly TimeSpan SessionTimeout = TimeSpan.FromMinutes(30);

    public SessionExpiryJob(PmsDbContext db, ILogger<SessionExpiryJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3)]
    public async Task ExecuteAsync(CancellationToken ct)
    {
        var cutoff = DateTime.UtcNow - SessionTimeout;

        var expiredSessions = await _db.ConversationSessions
            .Where(s => s.Status == SessionStatus.Active && s.LastActivityAt < cutoff)
            .ToListAsync(ct);

        foreach (var session in expiredSessions)
        {
            session.Expire();
        }

        await _db.SaveChangesAsync(ct);

        if (expiredSessions.Count > 0)
        {
            _logger.LogInformation("Session expiry job: expired {Count} inactive sessions", expiredSessions.Count);
        }
    }
}
