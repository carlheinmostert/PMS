using Hangfire;
using Microsoft.Extensions.Logging;

namespace PMS.Infrastructure.Jobs;

/// <summary>
/// Scheduled job that syncs employee data from Sage HR.
/// Currently a placeholder — the Sage API sync data provider will be
/// implemented in a future phase when API integration is built.
/// </summary>
public class SageSyncJob
{
    private readonly ILogger<SageSyncJob> _logger;

    public SageSyncJob(ILogger<SageSyncJob> logger)
    {
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3)]
    public Task ExecuteAsync(CancellationToken ct)
    {
        _logger.LogInformation("Sage sync job triggered — Sage API provider not yet configured, skipping");
        return Task.CompletedTask;
    }
}
