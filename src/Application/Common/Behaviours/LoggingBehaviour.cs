using MediatR.Pipeline;
using Microsoft.Extensions.Logging;

namespace HighVolumeDataImport.Application.Common.Behaviours;

/// <summary>Logs request names only; request payloads can contain sensitive CSV data.</summary>
public sealed class LoggingBehaviour<TRequest> : IRequestPreProcessor<TRequest>
    where TRequest : notnull
{
    private readonly ILogger<TRequest> _logger;

    public LoggingBehaviour(ILogger<TRequest> logger) => _logger = logger;

    public Task Process(TRequest request, CancellationToken cancellationToken)
    {
        _logger.LogDebug("Handling {RequestName}", typeof(TRequest).Name);
        return Task.CompletedTask;
    }
}
