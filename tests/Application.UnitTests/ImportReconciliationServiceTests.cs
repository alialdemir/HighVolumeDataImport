using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Imports.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Shouldly;

namespace HighVolumeDataImport.Application.UnitTests;

[TestFixture]
public class ImportReconciliationServiceTests
{
    [Test]
    public async Task Reconcile_ReenqueuesStalePendingImportsAndAssignsJobIds()
    {
        var id = Guid.NewGuid();
        var (service, repository, scheduler) = CreateService([id], assignSucceeds: true);

        await service.ReconcileAsync(CancellationToken.None);

        repository.Verify(r => r.ListStalePendingIdsAsync(It.Is<TimeSpan>(t => t.Minutes == 5), It.IsAny<CancellationToken>()), Times.Once);
        scheduler.Verify(s => s.EnqueueImportAsync(id, It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(r => r.TryAssignJobIdAsync(id, "reconciled-job", It.IsAny<CancellationToken>()), Times.Once);
        scheduler.Verify(s => s.CancelAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Reconcile_WhenAnotherSchedulerWins_CancelsDuplicateJob()
    {
        var id = Guid.NewGuid();
        var (service, repository, scheduler) = CreateService([id], assignSucceeds: false);

        await service.ReconcileAsync(CancellationToken.None);

        repository.Verify(r => r.TryAssignJobIdAsync(id, "reconciled-job", It.IsAny<CancellationToken>()), Times.Once);
        scheduler.Verify(s => s.CancelAsync("reconciled-job", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Reconcile_WithoutStaleImports_DoesNothing()
    {
        var (service, repository, scheduler) = CreateService([], assignSucceeds: true);

        await service.ReconcileAsync(CancellationToken.None);

        scheduler.Verify(s => s.EnqueueImportAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(r => r.TryAssignJobIdAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static (
        ImportReconciliationService Service,
        Mock<IImportRepository> Repository,
        Mock<IBackgroundJobScheduler> Scheduler) CreateService(IReadOnlyList<Guid> staleIds, bool assignSucceeds)
    {
        var repository = new Mock<IImportRepository>();
        repository.Setup(r => r.ListStalePendingIdsAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(staleIds);
        repository.Setup(r => r.TryAssignJobIdAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(assignSucceeds);

        var scheduler = new Mock<IBackgroundJobScheduler>();
        scheduler.Setup(s => s.EnqueueImportAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("reconciled-job");
        scheduler.Setup(s => s.CancelAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return (new ImportReconciliationService(
                repository.Object,
                scheduler.Object,
                Options.Create(TestSupport.Options()),
                NullLogger<ImportReconciliationService>.Instance),
            repository,
            scheduler);
    }
}
