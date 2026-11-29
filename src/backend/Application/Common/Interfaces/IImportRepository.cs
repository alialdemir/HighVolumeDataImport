using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;

namespace HighVolumeDataImport.Application.Common.Interfaces;

public interface IImportRepository
{
    Task<ImportJob?> GetByIdAsync(Guid id, bool asNoTracking, CancellationToken cancellationToken);

    /// <summary>
    /// Atomically claims a pending job. Returns null when another worker already claimed it.
    /// </summary>
    Task<ImportJob?> TryClaimAsync(Guid id, CancellationToken cancellationToken);

    Task<ImportStatus?> GetStatusAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Highest physical row number committed by a completed batch.</summary>
    Task<int> GetLastCompletedRowAsync(Guid id, CancellationToken cancellationToken);

    Task<PaginatedResult<ImportJob>> ListAsync(
        int page,
        int pageSize,
        ImportStatus? status,
        string? search,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken);

    /// <summary>Reads the persisted per-user counters; never aggregates import_jobs on read.</summary>
    Task<ImportStats> GetStatsAsync(string userId, CancellationToken cancellationToken);

    Task<PaginatedResult<Customer>> ListCustomersAsync(
        int page,
        int pageSize,
        Guid? importJobId,
        string? search,
        CancellationToken cancellationToken);

    Task<PaginatedResult<ImportError>> ListErrorsAsync(
        Guid importJobId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    IAsyncEnumerable<ImportError> StreamErrorsAsync(Guid importJobId, CancellationToken cancellationToken);

    Task DeleteBatchesAndErrorsAsync(Guid importJobId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> ListStalePendingIdsAsync(TimeSpan maxAge, CancellationToken cancellationToken);

    /// <summary>Assigns a Hangfire job id only if the import is still pending without one.</summary>
    Task<bool> TryAssignJobIdAsync(Guid importJobId, string jobId, CancellationToken cancellationToken);
}
