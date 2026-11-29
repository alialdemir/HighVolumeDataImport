using HighVolumeDataImport.Application.Common.Exceptions;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace HighVolumeDataImport.Application.Imports.Commands.CancelImport;

public sealed record CancelImportCommand(Guid Id) : IRequest<ImportDto>;

public sealed class CancelImportCommandHandler : IRequestHandler<CancelImportCommand, ImportDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IImportRepository _repository;
    private readonly IImportStatsWriter _statsWriter;
    private readonly IBackgroundJobScheduler _scheduler;
    private readonly ILogger<CancelImportCommandHandler> _logger;

    public CancelImportCommandHandler(
        IApplicationDbContext db,
        IImportRepository repository,
        IImportStatsWriter statsWriter,
        IBackgroundJobScheduler scheduler,
        ILogger<CancelImportCommandHandler> logger)
    {
        _db = db;
        _repository = repository;
        _statsWriter = statsWriter;
        _scheduler = scheduler;
        _logger = logger;
    }

    public async Task<ImportDto> Handle(CancelImportCommand request, CancellationToken cancellationToken)
    {
        var job = await _repository.GetByIdAsync(request.Id, asNoTracking: false, cancellationToken);
        if (job is null) throw new NotFoundException(nameof(ImportJob), request.Id.ToString());

        job.Cancel();
        await _statsWriter.ApplyAndSaveAsync(ImportStatistics.LocalUserId, cancellationToken);

        if (!string.IsNullOrWhiteSpace(job.HangfireJobId))
        {
            try
            {
                await _scheduler.CancelAsync(job.HangfireJobId, cancellationToken);
            }
            catch (Exception ex)
            {
                // Domain status is authoritative: the worker checks it at every batch boundary.
                _logger.LogWarning(ex, "Could not cancel Hangfire job {JobId} for import {ImportId}", job.HangfireJobId, job.Id);
            }
        }

        return ImportMappings.ToDto(job);
    }
}
