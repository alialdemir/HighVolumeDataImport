using HighVolumeDataImport.Application.Imports.Commands.ProcessImport;
using MediatR;
using Microsoft.Extensions.Hosting;

namespace HighVolumeDataImport.Infrastructure.Jobs;

/// <summary>
/// Hangfire entry point. Only the Worker executes this class; the API merely enqueues it.
/// Host shutdown is propagated into the processing pipeline for graceful stops.
/// </summary>
public sealed class ImportProcessingJob
{
    private readonly ISender _sender;
    private readonly IHostApplicationLifetime _lifetime;

    public ImportProcessingJob(ISender sender, IHostApplicationLifetime lifetime)
    {
        _sender = sender;
        _lifetime = lifetime;
    }

    public async Task Execute(Guid importJobId)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.ApplicationStopping);
        await _sender.Send(new ProcessImportCommand(importJobId), linked.Token);
    }
}
