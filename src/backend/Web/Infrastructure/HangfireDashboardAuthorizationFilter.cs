using System.Net;
using System.Security.Cryptography;
using System.Text;
using Hangfire.Dashboard;
using Microsoft.Extensions.Configuration;

namespace HighVolumeDataImport.Web.Infrastructure;

/// <summary>
/// Allows Hangfire dashboard access from the local dev loop and, for proxied
/// deployments, from requests carrying the configured <c>X-Api-Key</c>.
/// </summary>
public sealed class HangfireDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    private readonly string? _expectedKey;

    public HangfireDashboardAuthorizationFilter(IConfiguration configuration) =>
        _expectedKey = configuration["Security:ApiKey"];

    public bool Authorize(DashboardContext context)
    {
        var http = context.GetHttpContext();
        var remoteAddress = http.Connection.RemoteIpAddress;
        if (remoteAddress is null || IPAddress.IsLoopback(remoteAddress)) return true;

        if (string.IsNullOrWhiteSpace(_expectedKey)) return false;
        if (!http.Request.Headers.TryGetValue(ApiKeyMiddleware.HeaderName, out var providedKey)) return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(providedKey.ToString()),
            Encoding.UTF8.GetBytes(_expectedKey));
    }
}
