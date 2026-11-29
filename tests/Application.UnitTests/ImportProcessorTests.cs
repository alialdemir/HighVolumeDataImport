using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Application.Common.Validation;
using HighVolumeDataImport.Application.Imports.Services;
using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Shouldly;

namespace HighVolumeDataImport.Application.UnitTests;

[TestFixture]
public class ImportProcessorTests
{
    [Test]
    public async Task ProcessAsync_WithValidRows_InsertsAllAndCompletes()
    {
        var fixture = new ProcessorFixture(
        [
            TestSupport.ValidRow(2, 1),
            TestSupport.ValidRow(3, 2)
        ]);

        await fixture.ProcessAsync();

        fixture.Job.Status.ShouldBe(ImportStatus.Completed);
        fixture.Job.TotalRecords.ShouldBe(2);
        fixture.Job.ProcessedRecords.ShouldBe(2);
        fixture.Job.SuccessfulRecords.ShouldBe(2);
        fixture.Job.FailedRecords.ShouldBe(0);
        fixture.Inserted.Select(c => c.NormalizedEmail).ShouldBe(
            ["customer1@example.com", "customer2@example.com"]);
        fixture.Inserted.Select(c => c.DisplayEmail).ShouldBe(
            ["cu***@example.com", "cu***@example.com"]);
        fixture.Inserted.ShouldAllBe(c => c.DisplayNationalId.Length == 11
            && c.DisplayNationalId.Contains('•'));
        fixture.Importer.Verify(i => i.ImportAsync(fixture.Job.Id, It.IsAny<IReadOnlyList<Customer>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ProcessAsync_WithInvalidRow_ReportsItAndContinues()
    {
        var invalid = TestSupport.ValidRow(3, 2) with { NationalId = "12345678901" };
        var fixture = new ProcessorFixture([TestSupport.ValidRow(2, 1), invalid]);

        await fixture.ProcessAsync();

        fixture.Job.Status.ShouldBe(ImportStatus.PartiallyCompleted);
        fixture.Job.SuccessfulRecords.ShouldBe(1);
        fixture.Job.FailedRecords.ShouldBe(1);
        fixture.WrittenErrors.ShouldContain(e => e.ErrorCode == ValidationCodes.InvalidNationalId && e.RowNumber == 3);
        fixture.Inserted.Count.ShouldBe(1);
    }

    [Test]
    public async Task ProcessAsync_WithCaseInsensitiveEmailDuplicate_RejectsSecondRow()
    {
        var first = TestSupport.ValidRow(2, 1) with { Email = "Ayse@Example.COM" };
        var second = TestSupport.ValidRow(3, 2) with { Email = "ayse@example.com" };
        var fixture = new ProcessorFixture([first, second]);

        await fixture.ProcessAsync();

        fixture.Inserted.Count.ShouldBe(1);
        fixture.Job.DuplicateRecords.ShouldBe(1);
        fixture.Job.Status.ShouldBe(ImportStatus.PartiallyCompleted);
        fixture.WrittenErrors.ShouldContain(e => e.ErrorCode == ValidationCodes.DuplicateInFile && e.RowNumber == 3);
    }

    [Test]
    public async Task ProcessAsync_AtBatchBoundary_FlushesEachBatch()
    {
        var fixture = new ProcessorFixture(
        [
            TestSupport.ValidRow(2, 1),
            TestSupport.ValidRow(3, 2),
            TestSupport.ValidRow(4, 3)
        ], batchSize: 1);

        await fixture.ProcessAsync();

        fixture.Importer.Verify(i => i.ImportAsync(fixture.Job.Id, It.IsAny<IReadOnlyList<Customer>>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
        fixture.Batches.Count.ShouldBe(3);
        fixture.Job.CurrentBatch.ShouldBe(3);
        fixture.Job.SuccessfulRecords.ShouldBe(3);
    }

    [Test]
    public async Task ProcessAsync_WithCommittedRows_ResumesAfterLastCompletedRow()
    {
        var fixture = new ProcessorFixture(
        [
            TestSupport.ValidRow(1, 1),
            TestSupport.ValidRow(2, 2)
        ], lastCompletedRow: 1);

        await fixture.ProcessAsync();

        fixture.Job.TotalRecords.ShouldBe(2);
        fixture.Job.ProcessedRecords.ShouldBe(1);
        fixture.Inserted.Single().CustomerId.ShouldBe("CUST-000000002");
    }

    [Test]
    public async Task ProcessAsync_WithDatabaseDuplicates_ReportsThemWithoutDoubleCounting()
    {
        var fixture = new ProcessorFixture(
        [
            TestSupport.ValidRow(2, 1),
            TestSupport.ValidRow(3, 2)
        ], insertedRowsOverride: 1);

        await fixture.ProcessAsync();

        fixture.Job.ProcessedRecords.ShouldBe(2);
        fixture.Job.SuccessfulRecords.ShouldBe(1);
        fixture.Job.DuplicateRecords.ShouldBe(1);
        fixture.WrittenErrors.ShouldContain(e => e.ErrorCode == ValidationCodes.DuplicateInDatabase);
    }

    [Test]
    public async Task ProcessAsync_WhenClaimFails_DoesNotProcessAnything()
    {
        var fixture = new ProcessorFixture([TestSupport.ValidRow(2, 1)], claimSucceeds: false);

        await fixture.ProcessAsync();

        fixture.Importer.Verify(i => i.ImportAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Customer>>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.Batches.ShouldBeEmpty();
    }

    [Test]
    public async Task ProcessAsync_WhenStatusChangesMidImport_StopsAtBatchBoundary()
    {
        var fixture = new ProcessorFixture(
        [
            TestSupport.ValidRow(2, 1),
            TestSupport.ValidRow(3, 2)
        ], batchSize: 1);
        fixture.SetStatusSequence(ImportStatus.Processing, ImportStatus.Cancelled);

        await fixture.ProcessAsync();

        fixture.Importer.Verify(i => i.ImportAsync(fixture.Job.Id, It.IsAny<IReadOnlyList<Customer>>(), It.IsAny<CancellationToken>()), Times.Once);
        fixture.Batches.Count.ShouldBe(1);
        fixture.Job.Status.ShouldBe(ImportStatus.Processing);
    }

    [Test]
    public async Task ProcessAsync_WithCancelledToken_DoesNotClaimOrProcess()
    {
        var fixture = new ProcessorFixture([TestSupport.ValidRow(2, 1)]);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() =>
            fixture.Processor.ProcessAsync(fixture.Job.Id, cts.Token));

        fixture.Repository.Verify(r => r.TryClaimAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        fixture.Importer.Verify(i => i.ImportAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Customer>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class ProcessorFixture
    {
        public ProcessorFixture(
            IReadOnlyList<CustomerCsvRow> rows,
            int batchSize = 5000,
            int lastCompletedRow = 0,
            bool claimSucceeds = true,
            int? insertedRowsOverride = null)
        {
            var options = TestSupport.Options(batchSize);
            Job = claimSucceeds ? TestSupport.NewProcessingJob() : TestSupport.NewPendingJob();

            Db = TestSupport.MockContext();
            var batches = new List<ImportBatch>();
            var batchSet = new Mock<DbSet<ImportBatch>>();
            batchSet.Setup(s => s.Add(It.IsAny<ImportBatch>())).Callback<ImportBatch>(batches.Add).Returns(() => null!);
            Db.SetupGet(c => c.ImportBatches).Returns(batchSet.Object);
            Batches = batches;

            Repository = new Mock<IImportRepository>();
            Repository.Setup(r => r.TryClaimAsync(Job.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(claimSucceeds ? Job : null);
            Repository.Setup(r => r.GetLastCompletedRowAsync(Job.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(lastCompletedRow);
            Repository.Setup(r => r.GetStatusAsync(Job.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(ImportStatus.Processing);

            Storage = new Mock<IFileStorage>();
            Storage.Setup(s => s.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new MemoryStream());

            CsvReader = new Mock<ICsvReader>();
            CsvReader.Setup(r => r.ReadAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
                .Returns((Stream stream, CancellationToken token) => TestSupport.ToAsyncEnumerable(rows, token));

            Inserted = [];
            Importer = new Mock<ICustomerBulkImporter>();
            Importer.Setup(i => i.ImportAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Customer>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid jobId, IReadOnlyList<Customer> customers, CancellationToken token) =>
                {
                    Inserted.AddRange(customers);
                    return new BulkInsertResult(insertedRowsOverride ?? customers.Count);
                });

            WrittenErrors = [];
            ErrorWriter = new Mock<IImportErrorWriter>();
            ErrorWriter.Setup(w => w.WriteAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<ImportError>>(), It.IsAny<CancellationToken>()))
                .Callback((Guid jobId, IReadOnlyList<ImportError> errors, CancellationToken token) => WrittenErrors.AddRange(errors))
                .Returns(Task.CompletedTask);

            var statsWriter = new Mock<IImportStatsWriter>();
            statsWriter.Setup(s => s.ApplyAndSaveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            Processor = new ImportProcessor(
                Db.Object,
                Repository.Object,
                statsWriter.Object,
                Storage.Object,
                CsvReader.Object,
                new CustomerCsvRowValidator(),
                Importer.Object,
                ErrorWriter.Object,
                new ImportConcurrencyLimiter(Options.Create(options)),
                Options.Create(options),
                NullLogger<ImportProcessor>.Instance);
        }

        public ImportJob Job { get; }
        public Mock<IApplicationDbContext> Db { get; }
        public Mock<IImportRepository> Repository { get; }
        public Mock<IFileStorage> Storage { get; }
        public Mock<ICsvReader> CsvReader { get; }
        public Mock<ICustomerBulkImporter> Importer { get; }
        public Mock<IImportErrorWriter> ErrorWriter { get; }
        public ImportProcessor Processor { get; }
        public List<Customer> Inserted { get; }
        public List<ImportError> WrittenErrors { get; }
        public List<ImportBatch> Batches { get; }

        public void SetStatusSequence(params ImportStatus[] statuses)
        {
            var setup = Repository.SetupSequence(r => r.GetStatusAsync(Job.Id, It.IsAny<CancellationToken>()));
            foreach (var status in statuses) setup.ReturnsAsync(status);
        }

        public Task ProcessAsync() => Processor.ProcessAsync(Job.Id, CancellationToken.None);
    }
}
