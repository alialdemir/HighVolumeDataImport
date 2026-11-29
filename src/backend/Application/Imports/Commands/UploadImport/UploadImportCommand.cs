using HighVolumeDataImport.Application.Common.Exceptions;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Domain.Entities;
using Microsoft.Extensions.Logging;
using ValidationException = HighVolumeDataImport.Application.Common.Exceptions.ValidationException;

namespace HighVolumeDataImport.Application.Imports.Commands.UploadImport;

/// <summary>
/// Stores an uploaded CSV on shared storage, creates the ImportJob and enqueues processing.
/// The file content is never held in memory.
/// </summary>
public sealed record UploadImportCommand(Stream Content, string FileName, long Length) : IRequest<UploadImportResult>;

public sealed class UploadImportCommandHandler : IRequestHandler<UploadImportCommand, UploadImportResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IFileStorage _fileStorage;
    private readonly ICsvReader _csvReader;
    private readonly IBackgroundJobScheduler _scheduler;
    private readonly IImportStatsWriter _statsWriter;
    private readonly ILogger<UploadImportCommandHandler> _logger;

    public UploadImportCommandHandler(
        IApplicationDbContext db,
        IFileStorage fileStorage,
        ICsvReader csvReader,
        IBackgroundJobScheduler scheduler,
        IImportStatsWriter statsWriter,
        ILogger<UploadImportCommandHandler> logger)
    {
        _db = db;
        _fileStorage = fileStorage;
        _csvReader = csvReader;
        _scheduler = scheduler;
        _statsWriter = statsWriter;
        _logger = logger;
    }

    public async Task<UploadImportResult> Handle(UploadImportCommand request, CancellationToken cancellationToken)
    {
        var storedPath = await _fileStorage.SaveAsync(request.Content, request.FileName, cancellationToken);

        ImportJob? job = null;
        try
        {
            await using (var stream = await _fileStorage.OpenReadAsync(storedPath, cancellationToken))
            {
                if (!await _csvReader.HasValidHeaderAsync(stream, cancellationToken))
                {
                    throw new ValidationException(new Dictionary<string, string[]>
                    {
                        ["File"] = ["CSV başlığı geçersiz. Beklenen alanlar: Customer ID, First Name, Last Name, National ID, Email, Phone, Birth Date, Created Date."]
                    });
                }
            }

            job = ImportJob.Create(request.FileName, storedPath, request.Length);
            _db.ImportJobs.Add(job);
            // New job: +1 total import and +1 active import, written with the job itself.
            await _statsWriter.ApplyAndSaveAsync(ImportStatistics.LocalUserId, cancellationToken);

            var hangfireJobId = await _scheduler.EnqueueImportAsync(job.Id, cancellationToken);
            job.SetHangfireJobId(hangfireJobId);
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Import {ImportId} queued as job {JobId} ({FileName}, {FileSize} bytes)",
                job.Id, hangfireJobId, job.FileName, job.FileSize);

            return new UploadImportResult(job.Id, job.Status, "Import işlemi kuyruğa alındı.");
        }
        catch
        {
            // Never leave an ownerless Pending job or an orphaned file behind.
            if (job is not null)
            {
                _db.ImportJobs.Remove(job);
                try
                {
                    // Roll the job's contribution back together with its removal.
                    await _statsWriter.ApplyAndSaveAsync(ImportStatistics.LocalUserId, CancellationToken.None);
                }
                catch (Exception cleanupException)
                {
                    _logger.LogError(cleanupException, "Failed to remove import {ImportId} after upload failure", job.Id);
                }
            }

            try
            {
                await _fileStorage.DeleteAsync(storedPath, CancellationToken.None);
            }
            catch (Exception cleanupException)
            {
                _logger.LogError(cleanupException, "Failed to remove uploaded file {Path} after upload failure", storedPath);
            }

            throw;
        }
    }
}
