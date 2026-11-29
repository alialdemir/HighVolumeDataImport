namespace HighVolumeDataImport.Application.Common.Interfaces;

/// <summary>Application-level abstraction that keeps Hangfire out of the domain and application logic.</summary>
public interface IBackgroundJobScheduler
{
    /// <summary>Enqueues processing for an import id and returns the provider job id.</summary>
    Task<string> EnqueueImportAsync(Guid importJobId, CancellationToken cancellationToken);

    /// <summary>Best-effort cancellation of a queued or running provider job.</summary>
    Task CancelAsync(string jobId, CancellationToken cancellationToken);
}
