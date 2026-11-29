using HighVolumeDataImport.Application.Common.Exceptions;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Domain.Entities;

namespace HighVolumeDataImport.Application.Imports.Commands.RetryImport;

public sealed record RetryImportCommand(Guid Id) : IRequest<ImportDto>;

public sealed class RetryImportCommandHandler : IRequestHandler<RetryImportCommand, ImportDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IImportRepository _repository;
    private readonly IImportStatsWriter _statsWriter;
    private readonly IBackgroundJobScheduler _scheduler;

    public RetryImportCommandHandler(
        IApplicationDbContext db,
        IImportRepository repository,
        IImportStatsWriter statsWriter,
        IBackgroundJobScheduler scheduler)
    {
        _db = db;
        _repository = repository;
        _statsWriter = statsWriter;
        _scheduler = scheduler;
    }

    public async Task<ImportDto> Handle(RetryImportCommand request, CancellationToken cancellationToken)
    {
        var job = await _repository.GetByIdAsync(request.Id, asNoTracking: false, cancellationToken);
        if (job is null) throw new NotFoundException(nameof(ImportJob), request.Id.ToString());

        job.RequestRetry();
        await _repository.DeleteBatchesAndErrorsAsync(job.Id, cancellationToken);
        // Retry moves a terminal job back to active and clears its counters.
        await _statsWriter.ApplyAndSaveAsync(ImportStatistics.LocalUserId, cancellationToken);

        var hangfireJobId = await _scheduler.EnqueueImportAsync(job.Id, cancellationToken);
        job.SetHangfireJobId(hangfireJobId);
        await _db.SaveChangesAsync(cancellationToken);

        return ImportMappings.ToDto(job);
    }
}
