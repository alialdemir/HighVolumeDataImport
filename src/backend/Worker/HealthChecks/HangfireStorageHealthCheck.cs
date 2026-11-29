using Hangfire;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HighVolumeDataImport.Worker.HealthChecks;

public sealed class HangfireStorageHealthCheck : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var statistics = JobStorage.Current.GetMonitoringApi().GetStatistics();
            return Task.FromResult(HealthCheckResult.Healthy(
                $"Hangfire storage reachable ({statistics.Enqueued} enqueued jobs)."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Hangfire storage is not reachable.", ex));
        }
    }
}
