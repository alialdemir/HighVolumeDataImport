using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace HighVolumeDataImport.Application.Common.Behaviours;

public sealed class PerformanceBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<TRequest> _logger;

    public PerformanceBehaviour(ILogger<TRequest> logger) => _logger = logger;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var timer = Stopwatch.StartNew();
        var response = await next();
        timer.Stop();

        if (timer.ElapsedMilliseconds > 500)
        {
            _logger.LogWarning("Long running request {RequestName} took {ElapsedMilliseconds} ms",
                typeof(TRequest).Name, timer.ElapsedMilliseconds);
        }

        return response;
    }
}
