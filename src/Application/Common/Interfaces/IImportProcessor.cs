namespace HighVolumeDataImport.Application.Common.Interfaces;

/// <summary>Executes the whole streaming/validation/batching pipeline for one import.</summary>
public interface IImportProcessor
{
    Task ProcessAsync(Guid importJobId, CancellationToken cancellationToken);
}
