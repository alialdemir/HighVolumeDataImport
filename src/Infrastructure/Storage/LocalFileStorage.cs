using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HighVolumeDataImport.Infrastructure.Storage;

/// <summary>
/// Filesystem implementation intended for a shared, persistent volume mounted in both
/// API and Worker containers. Names are generated server-side to prevent path traversal.
/// </summary>
public sealed class LocalFileStorage : IFileStorage
{
    private const int BufferSize = 64 * 1024;
    private readonly string _basePath;
    private readonly ILogger<LocalFileStorage> _logger;

    public LocalFileStorage(IOptions<StorageOptions> options, ILogger<LocalFileStorage> logger)
    {
        var configured = options.Value.BasePath;
        _basePath = Path.GetFullPath(Path.IsPathRooted(configured)
            ? configured
            : Path.Combine(Directory.GetCurrentDirectory(), configured));
        Directory.CreateDirectory(_basePath);
        _logger = logger;
    }

    public async Task<string> SaveAsync(Stream source, string fileName, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(fileName);
        if (!extension.Equals(".csv", StringComparison.OrdinalIgnoreCase)) extension = ".csv";

        var storedName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_basePath, storedName);

        await using (var target = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                         BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            await source.CopyToAsync(target, BufferSize, cancellationToken);
            await target.FlushAsync(cancellationToken);
        }

        _logger.LogInformation("Stored uploaded file as {StoredName} ({Length} bytes)", storedName, new FileInfo(fullPath).Length);
        return fullPath;
    }

    public Task<Stream> OpenReadAsync(string path, CancellationToken cancellationToken)
    {
        var fullPath = ResolveWithinBasePath(path);
        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read,
            BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string path, CancellationToken cancellationToken)
    {
        var fullPath = ResolveWithinBasePath(path);
        if (File.Exists(fullPath)) File.Delete(fullPath);
        return Task.CompletedTask;
    }

    private string ResolveWithinBasePath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        var prefix = _basePath.EndsWith(Path.DirectorySeparatorChar)
            ? _basePath
            : _basePath + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(prefix, StringComparison.Ordinal) && !fullPath.Equals(_basePath, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("Dosya erişimi storage kökü dışında değil.");
        }

        return fullPath;
    }
}
