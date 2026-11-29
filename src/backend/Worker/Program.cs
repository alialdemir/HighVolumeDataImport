using Hangfire;
using HighVolumeDataImport.Application.Imports.Services;
using HighVolumeDataImport.Infrastructure.Configuration;
using HighVolumeDataImport.Infrastructure.Data;
using HighVolumeDataImport.Worker.HealthChecks;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "HighVolumeDataImport.Worker")
    .WriteTo.Console(outputTemplate: "[{Timestamp:o} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"));

// Health endpoint is intentionally on a separate listener from the API. An
// explicit Worker:HealthUrls still wins (tests and standalone override), while
// Aspire's injected ASPNETCORE_URLS is respected when no override is supplied.
var configuredHealthUrls = builder.Configuration["Worker:HealthUrls"];
if (!string.IsNullOrWhiteSpace(configuredHealthUrls))
{
    builder.WebHost.UseUrls(configuredHealthUrls);
}

builder.AddServiceDefaults();
builder.AddApplicationServices();
builder.AddInfrastructureServices();

var hangfireOptions = builder.Configuration.GetSection(HangfireOptions.SectionName).Get<HangfireOptions>()
                      ?? new HangfireOptions();
var shutdownTimeout = TimeSpan.FromSeconds(
    builder.Configuration.GetValue<int>("Worker:ShutdownTimeoutSeconds", 30));

builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = shutdownTimeout);

// Hangfire Server lives ONLY here. The API is a client and never consumes jobs.
builder.Services.AddHangfireServer(options =>
{
    options.ServerName = $"{Environment.MachineName}:{Guid.NewGuid():N}";
    options.WorkerCount = Math.Max(1, hangfireOptions.WorkerCount);
    options.Queues = hangfireOptions.Queues.Length > 0 ? hangfireOptions.Queues : [hangfireOptions.QueueName];
    options.ShutdownTimeout = shutdownTimeout;
});

builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>("database", HealthStatus.Unhealthy, tags: ["ready"])
    .AddCheck<HangfireStorageHealthCheck>("hangfire_storage", HealthStatus.Unhealthy, tags: ["ready"]);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
#pragma warning disable CS0618 // Hangfire's QueueName property is obsolete in favour of an overload without a configurable queue.
    recurringJobs.AddOrUpdate<ImportReconciliationService>(
        "reconcile-stale-imports",
        service => service.Reconcile(),
        "*/1 * * * *",
        new RecurringJobOptions
        {
            TimeZone = TimeZoneInfo.Utc,
            QueueName = hangfireOptions.QueueName
        });
#pragma warning restore CS0618
}

app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Logger.LogInformation(
    "Worker starting: server={ServerName}, workers={WorkerCount}, queues={Queues}, shutdown={ShutdownTimeout}",
    $"{Environment.MachineName}", hangfireOptions.WorkerCount,
    string.Join(",", hangfireOptions.Queues), shutdownTimeout);

await app.RunAsync();

/// <summary>Exposed for Worker integration tests.</summary>
public partial class Program;
