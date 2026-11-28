using HighVolumeDataImport.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace HighVolumeDataImport.Web.Infrastructure;

/// <summary>
/// Converts known exceptions to RFC 9110 ProblemDetails. Unknown exceptions are logged
/// server-side and returned as a generic 500 without stack traces or sensitive data.
/// </summary>
public sealed class ProblemDetailsExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ProblemDetailsExceptionHandler> _logger;

    public ProblemDetailsExceptionHandler(ILogger<ProblemDetailsExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, problemDetails) = exception switch
        {
            ValidationException ve => (StatusCodes.Status400BadRequest, (ProblemDetails)new ValidationProblemDetails(ve.Errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed.",
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
            }),
            NotFoundException ne => (StatusCodes.Status404NotFound, new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "The specified resource was not found.",
                Detail = ne.Message,
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5"
            }),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.2"
            }),
            BadHttpRequestException be => (be.StatusCode, new ProblemDetails
            {
                Status = be.StatusCode,
                Title = "Invalid request.",
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
            }),
            _ => (StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Type = "https://tools.ietf.org/html/rfc9110#section-15.6.1"
            })
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

        // Results.Problem writes the RFC 7807 media type and serializes the payload with
        // the application's configured JSON options. WriteAsJsonAsync would reset the
        // content type to application/json and lose the problem+json contract.
        await Results.Problem(problemDetails).ExecuteAsync(httpContext);
        return true;
    }
}
