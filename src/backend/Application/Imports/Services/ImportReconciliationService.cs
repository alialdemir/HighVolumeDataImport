using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HighVolumeDataImport.Application.Imports.Services;

/// <summary>
/// Periodic safety net: re-enqueues imports that were persisted but never got a Hangfire job
/// (for example, if the scheduler call failed after the database transaction committed).
/// Duplicate enqueues are harmless because processing is claimed atomically and idempotently.
/// </summary>
public sealed class ImportReconciliationService
{
    private readonly IImportRepository _repository;
    private readonly IBackgroundJobScheduler _scheduler;
    private readonly ImportOptions _options;
    private readonly ILogger<ImportReconciliationService> _logger;

    public ImportReconciliationService(
        IImportRepository repository,
        IBackgroundJobScheduler scheduler,
        IOptions<ImportOptions> options,
        ILogger<ImportReconciliationService> logger)
    {
        _repository = repository;
        _scheduler = scheduler;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Parameterless entry point used by the Hangfire recurring job.</summary>
    public Task Reconcile() => ReconcileAsync(CancellationToken.None);

    public async Task ReconcileAsync(CancellationToken cancellationToken)
    {
        var staleIds = await _repository.ListStalePendingIdsAsync(
            TimeSpan.FromMinutes(Math.Max(1, _options.StalePendingMinutes)), cancellationToken);

        foreach (var id in staleIds)
        {
            var jobId = await _scheduler.EnqueueImportAsync(id, cancellationToken);
            if (await _repository.TryAssignJobIdAsync(id, jobId, cancellationToken))
            {
                _logger.LogInformation("Reconciled stale import {ImportId} with job {JobId}", id, jobId);
            }
            else
            {
                await _scheduler.CancelAsync(jobId, cancellationToken);
            }
        }
    }
}
