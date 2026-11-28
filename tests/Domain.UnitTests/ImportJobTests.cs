using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using HighVolumeDataImport.Domain.Exceptions;
using Shouldly;

namespace HighVolumeDataImport.Domain.UnitTests;

[TestFixture]
public class ImportJobTests
{
    private static ImportJob NewJob() => ImportJob.Create("customers.csv", "/storage/customers.csv", 1024);

    [Test]
    public void Create_StartsPendingWithEmptyCounters()
    {
        var job = NewJob();

        job.Status.ShouldBe(ImportStatus.Pending);
        job.Id.ShouldNotBe(Guid.Empty);
        job.ProcessedRecords.ShouldBe(0);
        job.TotalRecords.ShouldBe(0);
        job.StartedAt.ShouldBeNull();
        job.CompletedAt.ShouldBeNull();
        job.CreatedAt.ShouldBeGreaterThan(DateTimeOffset.MinValue);
        job.Version.ShouldBe(0);
    }

    [TestCase("", "/storage/a.csv", 1)]
    [TestCase("a.csv", "", 1)]
    [TestCase("a.csv", "/storage/a.csv", 0)]
    public void Create_WithInvalidArguments_Throws(string fileName, string path, long size)
    {
        Should.Throw<ArgumentException>(() => ImportJob.Create(fileName, path, size));
    }

    [Test]
    public void Start_MovesPendingJobToProcessing()
    {
        var job = NewJob();

        job.Start();

        job.Status.ShouldBe(ImportStatus.Processing);
        job.StartedAt.ShouldNotBeNull();
        job.Version.ShouldBe(1);
    }

    [Test]
    public void Start_WhenAlreadyProcessing_Throws()
    {
        var job = NewJob();
        job.Start();

        var exception = Should.Throw<InvalidImportStateException>(() => job.Start());

        exception.CurrentStatus.ShouldBe(ImportStatus.Processing);
        exception.Operation.ShouldBe(nameof(ImportJob.Start));
    }

    [Test]
    public void RecordBatch_AccumulatesCountersAndBatchNumber()
    {
        var job = NewJob();
        job.Start();

        job.RecordBatch(processed: 10, successful: 7, failed: 2, duplicate: 1, batchNumber: 1);
        job.RecordBatch(processed: 5, successful: 5, failed: 0, duplicate: 0, batchNumber: 2);

        job.ProcessedRecords.ShouldBe(15);
        job.SuccessfulRecords.ShouldBe(12);
        job.FailedRecords.ShouldBe(2);
        job.DuplicateRecords.ShouldBe(1);
        job.CurrentBatch.ShouldBe(2);
    }

    [Test]
    public void Complete_WithoutProblems_MarksCompleted()
    {
        var job = NewJob();
        job.Start();

        job.Complete();

        job.Status.ShouldBe(ImportStatus.Completed);
        job.CompletedAt.ShouldNotBeNull();
    }

    [Test]
    public void Complete_WithPartialFlag_MarksPartiallyCompleted()
    {
        var job = NewJob();
        job.Start();
        job.RecordBatch(3, 2, 1, 0, 1);

        job.Complete(partiallyCompleted: true);

        job.Status.ShouldBe(ImportStatus.PartiallyCompleted);
    }

    [Test]
    public void Complete_FromPending_Throws()
    {
        var job = NewJob();

        Should.Throw<InvalidImportStateException>(() => job.Complete());
    }

    [Test]
    public void Fail_RecordsMessageAndTerminalState()
    {
        var job = NewJob();
        job.Start();

        job.Fail("disk error");

        job.Status.ShouldBe(ImportStatus.Failed);
        job.ErrorMessage.ShouldBe("disk error");
        job.CompletedAt.ShouldNotBeNull();
    }

    [TestCase(ImportStatus.Pending)]
    [TestCase(ImportStatus.Processing)]
    public void Cancel_IsAllowedFromActiveStates(ImportStatus initial)
    {
        var job = NewJob();
        if (initial == ImportStatus.Processing) job.Start();

        job.Cancel();

        job.Status.ShouldBe(ImportStatus.Cancelled);
    }

    [Test]
    public void Cancel_FromCompleted_Throws()
    {
        var job = NewJob();
        job.Start();
        job.Complete();

        Should.Throw<InvalidImportStateException>(() => job.Cancel());
    }

    [Test]
    public void RequestRetry_ResetsCountersAndAllowsReprocessing()
    {
        var job = NewJob();
        job.Start();
        job.RecordBatch(5, 3, 1, 1, 1);
        job.Fail("boom");

        job.RequestRetry();

        job.Status.ShouldBe(ImportStatus.Pending);
        job.ProcessedRecords.ShouldBe(0);
        job.FailedRecords.ShouldBe(0);
        job.DuplicateRecords.ShouldBe(0);
        job.CurrentBatch.ShouldBe(0);
        job.ErrorMessage.ShouldBeNull();
        job.StartedAt.ShouldBeNull();
        job.HangfireJobId.ShouldBeNull();
    }

    [Test]
    public void RequestRetry_FromProcessing_Throws()
    {
        var job = NewJob();
        job.Start();

        Should.Throw<InvalidImportStateException>(() => job.RequestRetry());
    }

    [Test]
    public void RequeueAfterInterruption_KeepsCommittedBatchCounters()
    {
        var job = NewJob();
        job.Start();
        job.RecordBatch(100, 100, 0, 0, 1);

        job.RequeueAfterInterruption("shutdown");

        job.Status.ShouldBe(ImportStatus.Pending);
        job.SuccessfulRecords.ShouldBe(100);
        job.CurrentBatch.ShouldBe(1);
        job.ErrorMessage.ShouldBe("shutdown");
    }

    [Test]
    public void SetTotalRecords_RejectsNegativeValue()
    {
        var job = NewJob();

        Should.Throw<ArgumentOutOfRangeException>(() => job.SetTotalRecords(-1));
    }
}
