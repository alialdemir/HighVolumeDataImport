using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using Shouldly;

namespace HighVolumeDataImport.Domain.UnitTests;

[TestFixture]
public class ImportBatchTests
{
    private static readonly Guid JobId = Guid.NewGuid();

    [Test]
    public void Create_StartsPendingWithRowRange()
    {
        var batch = ImportBatch.Create(JobId, 1, 2, 5001);

        batch.ImportJobId.ShouldBe(JobId);
        batch.BatchNumber.ShouldBe(1);
        batch.StartRow.ShouldBe(2);
        batch.EndRow.ShouldBe(5001);
        batch.Status.ShouldBe(ImportBatchStatus.Pending);
        batch.StartedAt.ShouldBeNull();
        batch.CompletedAt.ShouldBeNull();
    }

    [TestCase(0, 1, 2)]
    [TestCase(1, 0, 2)]
    [TestCase(1, 3, 2)]
    public void Create_WithInvalidRangeOrNumber_Throws(int batchNumber, int startRow, int endRow)
    {
        Should.Throw<ArgumentException>(() => ImportBatch.Create(JobId, batchNumber, startRow, endRow));
    }

    [Test]
    public void Start_FromPending_MovesToProcessing()
    {
        var batch = ImportBatch.Create(JobId, 1, 1, 10);

        batch.Start();

        batch.Status.ShouldBe(ImportBatchStatus.Processing);
        batch.StartedAt.ShouldNotBeNull();
    }

    [Test]
    public void Start_FromProcessing_Throws()
    {
        var batch = ImportBatch.Create(JobId, 1, 1, 10);
        batch.Start();

        Should.Throw<InvalidOperationException>(() => batch.Start());
    }

    [Test]
    public void Complete_RecordsCountersAndCompletionTime()
    {
        var batch = ImportBatch.Create(JobId, 1, 1, 10);
        batch.Start();

        batch.Complete(processed: 10, successful: 8, failed: 2);

        batch.Status.ShouldBe(ImportBatchStatus.Completed);
        batch.ProcessedRecords.ShouldBe(10);
        batch.SuccessfulRecords.ShouldBe(8);
        batch.FailedRecords.ShouldBe(2);
        batch.CompletedAt.ShouldNotBeNull();
    }

    [Test]
    public void Complete_FromPending_Throws()
    {
        var batch = ImportBatch.Create(JobId, 1, 1, 10);

        Should.Throw<InvalidOperationException>(() => batch.Complete(1, 1, 0));
    }

    [Test]
    public void Fail_FromProcessing_MovesToFailed()
    {
        var batch = ImportBatch.Create(JobId, 1, 1, 10);
        batch.Start();

        batch.Fail();

        batch.Status.ShouldBe(ImportBatchStatus.Failed);
        batch.CompletedAt.ShouldNotBeNull();
    }

    [Test]
    public void Fail_FromCompleted_Throws()
    {
        var batch = ImportBatch.Create(JobId, 1, 1, 10);
        batch.Start();
        batch.Complete(1, 1, 0);

        Should.Throw<InvalidOperationException>(() => batch.Fail());
    }
}
