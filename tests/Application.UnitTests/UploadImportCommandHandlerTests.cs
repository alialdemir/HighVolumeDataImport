using HighVolumeDataImport.Application.Common.Exceptions;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Imports.Commands.UploadImport;
using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Shouldly;

namespace HighVolumeDataImport.Application.UnitTests;

[TestFixture]
public class UploadImportCommandHandlerTests
{
    [Test]
    public async Task Handle_WithValidHeader_CreatesJobAndEnqueuesOnlyImportId()
    {
        var (handler, storedJobs, storage, reader, scheduler) = CreateHandler();
        reader.Setup(r => r.HasValidHeaderAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        scheduler.Setup(s => s.EnqueueImportAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("hangfire-1");
        await using var content = new MemoryStream([1, 2, 3]);

        var result = await handler.Handle(new UploadImportCommand(content, "customers.csv", 3), CancellationToken.None);

        result.Status.ShouldBe(ImportStatus.Pending);
        result.Message.ShouldBe("Import işlemi kuyruğa alındı.");
        result.ImportId.ShouldNotBe(Guid.Empty);
        storedJobs.ShouldContain(j => j.Id == result.ImportId && j.Status == ImportStatus.Pending);
        storedJobs.Single(j => j.Id == result.ImportId).HangfireJobId.ShouldBe("hangfire-1");
        storage.Verify(s => s.SaveAsync(content, "customers.csv", It.IsAny<CancellationToken>()), Times.Once);
        scheduler.Verify(s => s.EnqueueImportAsync(result.ImportId, It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_WithInvalidHeader_DoesNotCreateJobAndRemovesStoredFile()
    {
        var (handler, storedJobs, storage, reader, scheduler) = CreateHandler();
        reader.Setup(r => r.HasValidHeaderAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        using var content = new MemoryStream([1]);

        await Should.ThrowAsync<ValidationException>(() =>
            handler.Handle(new UploadImportCommand(content, "bad.csv", 1), CancellationToken.None));

        storedJobs.ShouldBeEmpty();
        storage.Verify(s => s.DeleteAsync("/storage/generated.csv", It.IsAny<CancellationToken>()), Times.Once);
        scheduler.Verify(s => s.EnqueueImportAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_WhenSchedulerFails_RemovesJobAndStoredFile()
    {
        var (handler, storedJobs, storage, reader, scheduler) = CreateHandler();
        reader.Setup(r => r.HasValidHeaderAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        scheduler.Setup(s => s.EnqueueImportAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Hangfire unavailable"));
        using var content = new MemoryStream([1]);

        await Should.ThrowAsync<InvalidOperationException>(() =>
            handler.Handle(new UploadImportCommand(content, "customers.csv", 1), CancellationToken.None));

        storedJobs.ShouldBeEmpty();
        storage.Verify(s => s.DeleteAsync("/storage/generated.csv", It.IsAny<CancellationToken>()), Times.Once);
    }

    private static (
        UploadImportCommandHandler Handler,
        List<ImportJob> StoredJobs,
        Mock<IFileStorage> Storage,
        Mock<ICsvReader> Reader,
        Mock<IBackgroundJobScheduler> Scheduler) CreateHandler()
    {
        var db = TestSupport.MockContext();
        var storedJobs = new List<ImportJob>();
        db.SetupGet(c => c.ImportJobs).Returns(() => MockDbSet(storedJobs));

        var storage = new Mock<IFileStorage>();
        storage.Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("/storage/generated.csv");
        storage.Setup(s => s.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new MemoryStream());
        storage.Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var reader = new Mock<ICsvReader>();
        var scheduler = new Mock<IBackgroundJobScheduler>();
        var statsWriter = new Mock<IImportStatsWriter>();
        statsWriter.Setup(s => s.ApplyAndSaveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new UploadImportCommandHandler(
            db.Object,
            storage.Object,
            reader.Object,
            scheduler.Object,
            statsWriter.Object,
            NullLogger<UploadImportCommandHandler>.Instance);

        return (handler, storedJobs, storage, reader, scheduler);
    }

    private static DbSet<ImportJob> MockDbSet(List<ImportJob> items)
    {
        var set = new Mock<DbSet<ImportJob>>();
        set.Setup(s => s.Add(It.IsAny<ImportJob>())).Callback<ImportJob>(items.Add).Returns(() => null!);
        set.Setup(s => s.Remove(It.IsAny<ImportJob>()))
            .Callback<ImportJob>(job => items.Remove(job))
            .Returns(() => null!);
        return set.Object;
    }
}
