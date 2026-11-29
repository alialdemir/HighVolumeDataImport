using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using HighVolumeDataImport.Infrastructure.Data.BulkImport;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace HighVolumeDataImport.Infrastructure.IntegrationTests;

[TestFixture]
public sealed class BulkWriterTests : DatabaseTestBase
{
    [Test]
    public async Task CustomerBulkImporter_InsertsRowsUsingBinaryCopy()
    {
        var job = NewJob();
        await SeedJobsAsync(job);
        var customers = Enumerable.Range(1, 100).Select(i => NewCustomer(i, job.Id)).ToArray();

        var result = await new PostgresCustomerBulkImporter(CreateConfiguration())
            .ImportAsync(job.Id, customers, CancellationToken.None);

        result.InsertedRows.ShouldBe(100);
        await using var db = CreateDb();
        (await db.Customers.CountAsync()).ShouldBe(100);
        var stored = await db.Customers.AsNoTracking().SingleAsync(c => c.CustomerId == "CUST-000000001");
        stored.NationalId.ShouldBe(customers[0].NationalId);
        stored.DisplayNationalId.ShouldBe(customers[0].DisplayNationalId);
        stored.DisplayEmail.ShouldBe(customers[0].DisplayEmail);
        stored.DisplayPhone.ShouldBe(customers[0].DisplayPhone);
        stored.NormalizedEmail.ShouldBe("customer1@example.com");
        stored.BirthDate.ShouldBe(new DateOnly(1990, 1, 1));
    }

    [Test]
    public async Task CustomerBulkImporter_ReplayingTheSameBatchDoesNotDuplicateRows()
    {
        var job = NewJob();
        await SeedJobsAsync(job);
        var customers = Enumerable.Range(1, 50).Select(i => NewCustomer(i, job.Id)).ToArray();
        var importer = new PostgresCustomerBulkImporter(CreateConfiguration());

        var first = await importer.ImportAsync(job.Id, customers, CancellationToken.None);
        var second = await importer.ImportAsync(job.Id, customers, CancellationToken.None);

        first.InsertedRows.ShouldBe(50);
        second.InsertedRows.ShouldBe(0);
        await using var db = CreateDb();
        (await db.Customers.CountAsync()).ShouldBe(50);
    }

    [Test]
    public async Task CustomerBulkImporter_SkipsRowsConflictingWithExistingDatabaseRecords()
    {
        var job = NewJob();
        await using (var seed = CreateDb())
        {
            seed.ImportJobs.Add(job);
            seed.Customers.Add(NewCustomer(1, job.Id));
            await seed.SaveChangesAsync();
        }

        var overlapping = NewCustomer(2, job.Id, "customer1@example.com");
        var fresh = NewCustomer(3, job.Id);
        var result = await new PostgresCustomerBulkImporter(CreateConfiguration())
            .ImportAsync(job.Id, [overlapping, fresh], CancellationToken.None);

        result.InsertedRows.ShouldBe(1);
        await using var db = CreateDb();
        (await db.Customers.CountAsync()).ShouldBe(2);
        (await db.Customers.AnyAsync(c => c.CustomerId == overlapping.CustomerId)).ShouldBeFalse();
        (await db.Customers.AnyAsync(c => c.CustomerId == fresh.CustomerId)).ShouldBeTrue();
    }

    [Test]
    public async Task CustomerBulkImporter_WithConcurrentWriters_PreservesAllUniqueKeys()
    {
        const int writerCount = 4;
        const int rowsPerWriter = 100;
        var jobs = Enumerable.Range(0, writerCount).Select(_ => NewJob()).ToArray();
        await SeedJobsAsync(jobs);

        var counts = new int[writerCount];
        await Parallel.ForEachAsync(
            Enumerable.Range(0, writerCount),
            new ParallelOptions { MaxDegreeOfParallelism = writerCount },
            async (index, _) =>
            {
                var customers = Enumerable.Range(index * rowsPerWriter + 1, rowsPerWriter)
                    .Select(i => NewCustomer(i, jobs[index].Id))
                    .ToArray();
                var result = await new PostgresCustomerBulkImporter(CreateConfiguration())
                    .ImportAsync(jobs[index].Id, customers, CancellationToken.None);
                counts[index] = result.InsertedRows;
            });

        counts.ShouldAllBe(count => count == rowsPerWriter);
        await using var db = CreateDb();
        (await db.Customers.CountAsync()).ShouldBe(writerCount * rowsPerWriter);
        (await db.Customers.Select(c => c.CustomerId).Distinct().CountAsync()).ShouldBe(writerCount * rowsPerWriter);
    }

    [Test]
    public async Task ImportErrorWriter_ReplayingTheSameBatchDoesNotDuplicateErrors()
    {
        var job = NewJob();
        await SeedJobsAsync(job);
        var errors = Enumerable.Range(1, 25)
            .Select(row => ImportError.Create(job.Id, row, ImportErrorType.Validation, "INVALID_EMAIL", "bad email"))
            .ToArray();
        var writer = new PostgresImportErrorWriter(CreateConfiguration());

        await writer.WriteAsync(job.Id, errors, CancellationToken.None);
        await writer.WriteAsync(job.Id, errors, CancellationToken.None);

        await using var db = CreateDb();
        (await db.ImportErrors.CountAsync()).ShouldBe(25);
    }

    [Test]
    public async Task ImportErrorWriter_WithConcurrentWriters_DoesNotCreateDuplicateRows()
    {
        var job = NewJob();
        await SeedJobsAsync(job);
        var errors = Enumerable.Range(1, 25)
            .Select(row => ImportError.Create(job.Id, row, ImportErrorType.Validation, "INVALID_EMAIL", "bad email"))
            .ToArray();

        await Parallel.ForEachAsync(
            Enumerable.Range(0, 4),
            new ParallelOptions { MaxDegreeOfParallelism = 4 },
            async (_, _) =>
            {
                await new PostgresImportErrorWriter(CreateConfiguration())
                    .WriteAsync(job.Id, errors, CancellationToken.None);
            });

        await using var db = CreateDb();
        (await db.ImportErrors.CountAsync()).ShouldBe(25);
    }

    private static async Task SeedJobsAsync(params ImportJob[] jobs)
    {
        await using var db = CreateDb();
        db.ImportJobs.AddRange(jobs);
        await db.SaveChangesAsync();
    }
}
