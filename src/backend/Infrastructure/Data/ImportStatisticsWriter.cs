using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace HighVolumeDataImport.Infrastructure.Data;

/// <summary>
/// Turns tracked ImportJob changes into a delta for the per-user statistics row.
/// Pending → Processing is not a delta because both count as active; status changes
/// and batch counters are. The process-wide gate serializes the read-modify-write
/// of the shared row while several workers finish imports in parallel.
/// </summary>
public sealed class ImportStatisticsWriter : IImportStatsWriter
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly ApplicationDbContext _db;

    public ImportStatisticsWriter(ApplicationDbContext db) => _db = db;

    public async Task ApplyAndSaveAsync(string userId, CancellationToken cancellationToken)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            var delta = ImportStatisticsValues.Zero;

            foreach (var entry in _db.ChangeTracker.Entries<ImportJob>().ToArray())
            {
                if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                    continue;

                var before = entry.State == EntityState.Added
                    ? ImportStatisticsValues.Zero
                    : Contribution(entry.OriginalValues);
                var after = entry.State == EntityState.Deleted
                    ? ImportStatisticsValues.Zero
                    : Contribution(entry.CurrentValues);

                delta = delta.Plus(after).Minus(before);
            }

            if (!delta.IsZero)
            {
                var stats = _db.ImportStatistics.Local.FirstOrDefault(s => s.UserId == userId)
                            ?? await _db.ImportStatistics.FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);

                if (stats is null)
                {
                    stats = ImportStatistics.Create(userId);
                    _db.ImportStatistics.Add(stats);
                }

                stats.Apply(delta);
            }

            await _db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            Gate.Release();
        }
    }

    private static ImportStatisticsValues Contribution(PropertyValues values)
    {
        var status = ReadStatus(values);
        return new ImportStatisticsValues(
            TotalImports: 1,
            CompletedImports: status == ImportStatus.Completed ? 1 : 0,
            ActiveImports: status is ImportStatus.Pending or ImportStatus.Processing ? 1 : 0,
            PartiallyCompletedImports: status == ImportStatus.PartiallyCompleted ? 1 : 0,
            FailedImports: status == ImportStatus.Failed ? 1 : 0,
            CancelledImports: status == ImportStatus.Cancelled ? 1 : 0,
            TotalRecords: ReadCounter(values, nameof(ImportJob.TotalRecords)),
            ProcessedRecords: ReadCounter(values, nameof(ImportJob.ProcessedRecords)),
            SuccessfulRecords: ReadCounter(values, nameof(ImportJob.SuccessfulRecords)),
            FailedRecords: ReadCounter(values, nameof(ImportJob.FailedRecords)),
            DuplicateRecords: ReadCounter(values, nameof(ImportJob.DuplicateRecords)));
    }

    private static ImportStatus ReadStatus(PropertyValues values)
    {
        var raw = values[nameof(ImportJob.Status)]!;
        return raw is ImportStatus status ? status : (ImportStatus)Convert.ToInt32(raw);
    }

    private static long ReadCounter(PropertyValues values, string propertyName) =>
        Convert.ToInt64(values[propertyName] ?? 0);
}
