using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace HighVolumeDataImport.Infrastructure.IntegrationTests;

[TestFixture]
public class ImportStatisticsWriterTests : DatabaseTestBase
{
    [Test]
    public async Task ApplyAndSaveAsync_NewJob_PersistsTotalAndActiveCounters()
    {
        await using var db = CreateDb();
        db.ImportJobs.Add(NewJob());

        await new ImportStatisticsWriter(db)
            .ApplyAndSaveAsync(ImportStatistics.LocalUserId, CancellationToken.None);

        var stats = await ReadStatsAsync();
        stats.TotalImports.ShouldBe(1);
        stats.ActiveImports.ShouldBe(1);
        stats.CompletedImports.ShouldBe(0);
        stats.TotalRecords.ShouldBe(0);
    }

    [Test]
    public async Task ApplyAndSaveAsync_StatusAndBatchChanges_UpdateOnlyChangedCounters()
    {
        await using var db = CreateDb();
        var job = NewJob();
        db.ImportJobs.Add(job);
        var writer = new ImportStatisticsWriter(db);
        await writer.ApplyAndSaveAsync(ImportStatistics.LocalUserId, CancellationToken.None);

        job.Start();
        job.SetTotalRecords(10);
        job.RecordBatch(4, 3, 1, 0, 1);
        job.Complete();
        await writer.ApplyAndSaveAsync(ImportStatistics.LocalUserId, CancellationToken.None);

        var stats = await ReadStatsAsync();
        stats.TotalImports.ShouldBe(1);
        stats.ActiveImports.ShouldBe(0);
        stats.CompletedImports.ShouldBe(1);
        stats.TotalRecords.ShouldBe(10);
        stats.ProcessedRecords.ShouldBe(4);
        stats.SuccessfulRecords.ShouldBe(3);
        stats.FailedRecords.ShouldBe(1);
        stats.DuplicateRecords.ShouldBe(0);

        var stamp = await ReadUpdatedAtAsync();
        await writer.ApplyAndSaveAsync(ImportStatistics.LocalUserId, CancellationToken.None);

        // Nothing changed on the job, so the stats row was not written again.
        (await ReadUpdatedAtAsync()).ShouldBe(stamp);
    }

    [Test]
    public async Task GetStatsAsync_ReadsPersistedRow_NotImportJobs()
    {
        await using (var db = CreateDb())
        {
            db.ImportJobs.Add(NewJob());
            await new ImportStatisticsWriter(db)
                .ApplyAndSaveAsync(ImportStatistics.LocalUserId, CancellationToken.None);
        }

        // A direct job update bypasses the writer; the dashboard must not pick it up.
        await using (var db = CreateDb())
        {
            var job = await db.ImportJobs.SingleAsync();
            job.Start();
            job.SetTotalRecords(99);
            await db.SaveChangesAsync();
        }

        var stats = await ReadStatsAsync();
        stats.ActiveImports.ShouldBe(1);
        stats.TotalRecords.ShouldBe(0);
    }

    private static async Task<HighVolumeDataImport.Application.Common.Models.ImportStats> ReadStatsAsync()
    {
        await using var db = CreateDb();
        return await new ImportRepository(db)
            .GetStatsAsync(ImportStatistics.LocalUserId, CancellationToken.None);
    }

    private static async Task<DateTimeOffset> ReadUpdatedAtAsync()
    {
        await using var db = CreateDb();
        return await db.ImportStatistics
            .AsNoTracking()
            .Select(s => s.UpdatedAt)
            .SingleAsync();
    }
}
