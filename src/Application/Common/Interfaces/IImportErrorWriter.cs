using HighVolumeDataImport.Domain.Entities;

namespace HighVolumeDataImport.Application.Common.Interfaces;

/// <summary>Bulk, idempotent writer for validation errors.</summary>
public interface IImportErrorWriter
{
    Task WriteAsync(Guid importJobId, IReadOnlyList<ImportError> errors, CancellationToken cancellationToken);
}
