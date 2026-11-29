using HighVolumeDataImport.Application.Common.Exceptions;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Imports.Commands.CancelImport;
using HighVolumeDataImport.Application.Imports.Commands.RetryImport;
using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using HighVolumeDataImport.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Shouldly;

namespace HighVolumeDataImport.Application.UnitTests;

[TestFixture]
public class ImportCommandHandlerTests
{
    [Test]
    public async Task Retry_ResetsStateDeletesDiagnosticsAndEnqueuesNewJob()
    {
        var job = TestSupport.NewProcessingJob();
        job.RecordBatch(10, 8, 1, 1, 1);
        job.Fail("boom");
        var (handler, db, repository, scheduler, statsWriter) = CreateRetryHandler(job);
        scheduler.Setup(s => s.EnqueueImportAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync("retry-job");

        var result = await handler.Handle(new RetryImportCommand(job.Id), CancellationToken.None);

        result.Status.ShouldBe(ImportStatus.Pending);
        job.Status.ShouldBe(ImportStatus.Pending);
        job.ProcessedRecords.ShouldBe(0);
        job.CurrentBatch.ShouldBe(0);
        job.ErrorMessage.ShouldBeNull();
        job.HangfireJobId.ShouldBe("retry-job");
        repository.Verify(r => r.DeleteBatchesAndErrorsAsync(job.Id, It.IsAny<CancellationToken>()), Times.Once);
        statsWriter.Verify(s => s.ApplyAndSaveAsync(ImportStatistics.LocalUserId, It.IsAny<CancellationToken>()), Times.Once);
        db.Verify(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once); // Hangfire id only
        scheduler.Verify(s => s.EnqueueImportAsync(job.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Retry_WithUnknownId_ThrowsNotFound()
    {
        var (handler, _, repository, scheduler, _) = CreateRetryHandler(null);

        await Should.ThrowAsync<NotFoundException>(() =>
            handler.Handle(new RetryImportCommand(Guid.NewGuid()), CancellationToken.None));

        scheduler.Verify(s => s.EnqueueImportAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(r => r.DeleteBatchesAndErrorsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Retry_FromProcessing_IsRejectedWithoutEnqueueing()
    {
        var job = TestSupport.NewProcessingJob();
        var (handler, _, repository, scheduler, _) = CreateRetryHandler(job);

        await Should.ThrowAsync<InvalidImportStateException>(() =>
            handler.Handle(new RetryImportCommand(job.Id), CancellationToken.None));

        scheduler.Verify(s => s.EnqueueImportAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(r => r.DeleteBatchesAndErrorsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Cancel_StopsDomainJobAndCancelsHangfireJob()
    {
        var job = TestSupport.NewPendingJob();
        job.SetHangfireJobId("job-1");
        var (handler, _, _, scheduler, statsWriter) = CreateCancelHandler(job);

        var result = await handler.Handle(new CancelImportCommand(job.Id), CancellationToken.None);

        result.Status.ShouldBe(ImportStatus.Cancelled);
        job.Status.ShouldBe(ImportStatus.Cancelled);
        statsWriter.Verify(s => s.ApplyAndSaveAsync(ImportStatistics.LocalUserId, It.IsAny<CancellationToken>()), Times.Once);
        scheduler.Verify(s => s.CancelAsync("job-1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Cancel_WhenHangfireCancelFails_KeepsDomainStatusAuthoritative()
    {
        var job = TestSupport.NewPendingJob();
        job.SetHangfireJobId("job-1");
        var (handler, _, _, scheduler, _) = CreateCancelHandler(job);
        scheduler.Setup(s => s.CancelAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("storage down"));

        var result = await handler.Handle(new CancelImportCommand(job.Id), CancellationToken.None);

        result.Status.ShouldBe(ImportStatus.Cancelled);
    }

    [Test]
    public async Task Cancel_WithoutHangfireJobId_DoesNotCallScheduler()
    {
        var job = TestSupport.NewPendingJob();
        var (handler, _, _, scheduler, _) = CreateCancelHandler(job);

        await handler.Handle(new CancelImportCommand(job.Id), CancellationToken.None);

        scheduler.Verify(s => s.CancelAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Cancel_WithUnknownId_ThrowsNotFound()
    {
        var (handler, _, _, scheduler, _) = CreateCancelHandler(null);

        await Should.ThrowAsync<NotFoundException>(() =>
            handler.Handle(new CancelImportCommand(Guid.NewGuid()), CancellationToken.None));

        scheduler.Verify(s => s.CancelAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Cancel_FromCompleted_IsRejected()
    {
        var job = TestSupport.NewProcessingJob();
        job.Complete();
        var (handler, _, _, _, _) = CreateCancelHandler(job);

        await Should.ThrowAsync<InvalidImportStateException>(() =>
            handler.Handle(new CancelImportCommand(job.Id), CancellationToken.None));
    }

    private static (
        RetryImportCommandHandler Handler,
        Mock<IApplicationDbContext> Db,
        Mock<IImportRepository> Repository,
        Mock<IBackgroundJobScheduler> Scheduler,
        Mock<IImportStatsWriter> StatsWriter) CreateRetryHandler(ImportJob? job)
    {
        var db = TestSupport.MockContext();
        var repository = new Mock<IImportRepository>();
        repository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
        repository.Setup(r => r.DeleteBatchesAndErrorsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var scheduler = new Mock<IBackgroundJobScheduler>();
        scheduler.Setup(s => s.EnqueueImportAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("new-job");
        var statsWriter = new Mock<IImportStatsWriter>();
        statsWriter.Setup(s => s.ApplyAndSaveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return (new RetryImportCommandHandler(db.Object, repository.Object, statsWriter.Object, scheduler.Object),
            db, repository, scheduler, statsWriter);
    }

    private static (
        CancelImportCommandHandler Handler,
        Mock<IApplicationDbContext> Db,
        Mock<IImportRepository> Repository,
        Mock<IBackgroundJobScheduler> Scheduler,
        Mock<IImportStatsWriter> StatsWriter) CreateCancelHandler(ImportJob? job)
    {
        var db = TestSupport.MockContext();
        var repository = new Mock<IImportRepository>();
        repository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);
        var scheduler = new Mock<IBackgroundJobScheduler>();
        scheduler.Setup(s => s.CancelAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var statsWriter = new Mock<IImportStatsWriter>();
        statsWriter.Setup(s => s.ApplyAndSaveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return (new CancelImportCommandHandler(
                db.Object, repository.Object, statsWriter.Object, scheduler.Object,
                NullLogger<CancelImportCommandHandler>.Instance),
            db, repository, scheduler, statsWriter);
    }
}
