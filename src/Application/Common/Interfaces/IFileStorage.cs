namespace HighVolumeDataImport.Application.Common.Interfaces;

/// <summary>
/// Shared, persistent storage for uploaded CSV files. Both API and Worker use the same implementation.
/// </summary>
public interface IFileStorage
{
    /// <summary>Streams <paramref name="source"/> to durable storage and returns the stored path.</summary>
    Task<string> SaveAsync(Stream source, string fileName, CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync(string path, CancellationToken cancellationToken);

    Task DeleteAsync(string path, CancellationToken cancellationToken);
}
