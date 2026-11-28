using HighVolumeDataImport.Application.Common.Models;
using Microsoft.Extensions.Options;

namespace HighVolumeDataImport.Application.Imports.Services;

/// <summary>
/// Per-process limit on simultaneous imports. Multiplied by WorkerCount and instance count,
/// this bounds the pressure a worker fleet can put on PostgreSQL.
/// </summary>
public sealed class ImportConcurrencyLimiter
{
    private readonly SemaphoreSlim _semaphore;

    public ImportConcurrencyLimiter(IOptions<ImportOptions> options)
    {
        var limit = Math.Max(1, options.Value.MaxConcurrentImports);
        _semaphore = new SemaphoreSlim(limit, limit);
    }

    public Task WaitAsync(CancellationToken cancellationToken) => _semaphore.WaitAsync(cancellationToken);

    public void Release() => _semaphore.Release();
}
