namespace HighVolumeDataImport.Application.Common.Interfaces;

/// <summary>
/// Applies ImportJob status/counter changes to the per-user statistics row.
/// Every handler that can change an import's counters or status must call this
/// instead of <see cref="IApplicationDbContext.SaveChangesAsync"/>, so the job and
/// its aggregate contribution are persisted in the same transaction.
/// </summary>
public interface IImportStatsWriter
{
    Task ApplyAndSaveAsync(string userId, CancellationToken cancellationToken);
}
