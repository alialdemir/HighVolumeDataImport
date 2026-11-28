using System.Security.Cryptography;
using System.Text;

namespace HighVolumeDataImport.Web.Infrastructure;

/// <summary>
/// Optional defense-in-depth API key check. When no key is configured, the API is assumed
/// to sit behind a trusted gateway and no check is applied.
/// </summary>
public sealed class ApiKeyMiddleware
{
    public const string HeaderName = "X-Api-Key";
    private readonly RequestDelegate _next;
    private readonly string? _expectedKey;

    public ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _expectedKey = configuration["Security:ApiKey"];
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!string.IsNullOrWhiteSpace(_expectedKey) &&
            context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            if (!context.Request.Headers.TryGetValue(HeaderName, out var provided) ||
                !FixedTimeEquals(provided.ToString(), _expectedKey))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    status = StatusCodes.Status401Unauthorized,
                    title = "Invalid or missing API key."
                });
                return;
            }
        }

        await _next(context);
    }

    private static bool FixedTimeEquals(string provided, string expected)
    {
        var left = Encoding.UTF8.GetBytes(provided);
        var right = Encoding.UTF8.GetBytes(expected);
        return CryptographicOperations.FixedTimeEquals(left, right);
    }
}
