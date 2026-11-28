using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using HighVolumeDataImport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace HighVolumeDataImport.Infrastructure.IntegrationTests;

[TestFixture]
public sealed class ImportRepositoryTests : DatabaseTestBase
{
    [Test]
    public async Task TryClaimAsync_WithConcurrentWorkers_ClaimsExactlyOnce()
    {
        var job = NewJob();
        await using (var seed = CreateDb())
        {
            seed.ImportJobs.Add(job);
            await seed.SaveChangesAsync();
        }

        await using var first = CreateDb();
        await using var second = CreateDb();
        var claims = await Task.WhenAll(
            new ImportRepository(first).TryClaimAsync(job.Id, CancellationToken.None),
            new ImportRepository(second).TryClaimAsync(job.Id, CancellationToken.None));

        claims.Count(claim => claim is not null).ShouldBe(1);
        await using var verify = CreateDb();
        var stored = await verify.ImportJobs.AsNoTracking().SingleAsync();
        stored.Status.ShouldBe(ImportStatus.Processing);
        stored.Version.ShouldBe(1);
        stored.StartedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task TryClaimAsync_WhenAlreadyClaimed_ReturnsNull()
    {
        var job = NewJob();
        await using (var seed = CreateDb())
        {
            seed.ImportJobs.Add(job);
            await seed.SaveChangesAsync();
        }

        await using var first = CreateDb();
        var firstClaim = await new ImportRepository(first).TryClaimAsync(job.Id, CancellationToken.None);
        await using var second = CreateDb();
        var secondClaim = await new ImportRepository(second).TryClaimAsync(job.Id, CancellationToken.None);

        firstClaim.ShouldNotBeNull();
        secondClaim.ShouldBeNull();
    }

    [Test]
    public async Task GetLastCompletedRowAsync_IgnoresIncompleteBatches()
    {
        var job = NewJob();
        await using (var seed = CreateDb())
        {
            seed.ImportJobs.Add(job);
            var first = ImportBatch.Create(job.Id, 1, 1, 100);
            first.Start();
            first.Complete(100, 100, 0);
            seed.ImportBatches.Add(first);

            var second = ImportBatch.Create(job.Id, 2, 101, 200);
            second.Start();
            second.Complete(100, 100, 0);
            seed.ImportBatches.Add(second);

            seed.ImportBatches.Add(ImportBatch.Create(job.Id, 3, 201, 300));
            await seed.SaveChangesAsync();
        }

        await using var db = CreateDb();
        var lastRow = await new ImportRepository(db)
            .GetLastCompletedRowAsync(job.Id, CancellationToken.None);

        lastRow.ShouldBe(200);
    }

    [Test]
    public async Task StalePendingReconciliation_AssignsJobIdOnlyOnce()
    {
        var stale = NewJob();
        var fresh = NewJob();
        await using (var seed = CreateDb())
        {
            seed.ImportJobs.AddRange(stale, fresh);
            await seed.SaveChangesAsync();
        }

        await using (var db = CreateDb())
        {
            await db.ImportJobs
                .Where(j => j.Id == stale.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(j => j.CreatedAt, DateTimeOffset.UtcNow.AddMinutes(-10)));
        }

        await using var repositoryDb = CreateDb();
        var repository = new ImportRepository(repositoryDb);
        var staleIds = await repository.ListStalePendingIdsAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        staleIds.ShouldBe([stale.Id]);
        (await repository.TryAssignJobIdAsync(stale.Id, "job-1", CancellationToken.None)).ShouldBeTrue();
        (await repository.TryAssignJobIdAsync(stale.Id, "job-2", CancellationToken.None)).ShouldBeFalse();
        (await repository.ListStalePendingIdsAsync(TimeSpan.FromMinutes(5), CancellationToken.None)).ShouldBeEmpty();
    }

    [Test]
    public async Task DeleteBatchesAndErrorsAsync_RemovesOnlyTheRequestedJob()
    {
        var first = NewJob();
        var second = NewJob();
        await using (var seed = CreateDb())
        {
            seed.ImportJobs.AddRange(first, second);

            foreach (var job in new[] { first, second })
            {
                var batch = ImportBatch.Create(job.Id, 1, 1, 10);
                seed.ImportBatches.Add(batch);
                seed.ImportErrors.Add(ImportError.Create(job.Id, 1, ImportErrorType.Validation, "CODE", "bad row"));
            }

            await seed.SaveChangesAsync();
        }

        await using var db = CreateDb();
        await new ImportRepository(db).DeleteBatchesAndErrorsAsync(first.Id, CancellationToken.None);

        (await db.ImportBatches.CountAsync()).ShouldBe(1);
        (await db.ImportErrors.CountAsync()).ShouldBe(1);
        (await db.ImportBatches.SingleAsync()).ImportJobId.ShouldBe(second.Id);
        (await db.ImportErrors.SingleAsync()).ImportJobId.ShouldBe(second.Id);
    }

    [Test]
    public async Task StreamErrorsAsync_YieldsRowsInOrder()
    {
        var job = NewJob();
        await using (var seed = CreateDb())
        {
            seed.ImportJobs.Add(job);
            foreach (var row in new[] { 3, 1, 2 })
            {
                seed.ImportErrors.Add(ImportError.Create(job.Id, row, ImportErrorType.Validation, "CODE", $"row {row}"));
            }

            await seed.SaveChangesAsync();
        }

        await using var db = CreateDb();
        var rows = new List<int>();
        await foreach (var error in new ImportRepository(db).StreamErrorsAsync(job.Id, CancellationToken.None))
        {
            rows.Add(error.RowNumber);
        }

        rows.ShouldBe([1, 2, 3]);
    }
}
