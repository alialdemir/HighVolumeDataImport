using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Infrastructure.Configuration;
using Hangfire;
using Hangfire.States;
using Microsoft.Extensions.Options;

namespace HighVolumeDataImport.Infrastructure.Jobs;

public sealed class HangfireJobScheduler : IBackgroundJobScheduler
{
    private readonly IBackgroundJobClient _client;
    private readonly HangfireOptions _options;

    public HangfireJobScheduler(IBackgroundJobClient client, IOptions<HangfireOptions> options)
    {
        _client = client;
        _options = options.Value;
    }

    public Task<string> EnqueueImportAsync(Guid importJobId, CancellationToken cancellationToken)
    {
        var jobId = _client.Create<ImportProcessingJob>(
            job => job.Execute(importJobId),
            new EnqueuedState(_options.QueueName));
        return Task.FromResult(jobId);
    }

    public Task CancelAsync(string jobId, CancellationToken cancellationToken)
    {
        _client.Delete(jobId);
        return Task.CompletedTask;
    }
}
