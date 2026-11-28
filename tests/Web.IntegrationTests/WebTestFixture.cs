using HighVolumeDataImport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace HighVolumeDataImport.Web.IntegrationTests;

[NonParallelizable]
[SetUpFixture]
public sealed class WebTestFixture
{
    private static PostgreSqlContainer? _container;
    private static string? _connectionString;

    public static string ConnectionString =>
        _connectionString ?? throw new InvalidOperationException("PostgreSQL container is not running.");

    public static string StorageRoot { get; private set; } = string.Empty;

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        _container = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("highvolume_web_tests")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await _container.StartAsync();
        _connectionString = _container.GetConnectionString();
        StorageRoot = Path.Combine(Path.GetTempPath(), $"hvdi-web-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(StorageRoot);

        // WebApplicationFactory applies ConfigureAppConfiguration callbacks before the
        // minimal host adds its own providers, so appsettings.json would win. Environment
        // variables are part of the default provider chain and reliably override it.
        SetEnvironment("ConnectionStrings__HighVolumeDataImportDb", _connectionString);
        SetEnvironment("ImportStorage__BasePath", StorageRoot);
        SetEnvironment("Hangfire__QueueName", "imports");
        SetEnvironment("Hangfire__Queues__0", "imports");
        SetEnvironment("Hangfire__PollingIntervalSeconds", "1");
        SetEnvironment("Hangfire__InvisibilityTimeoutMinutes", "5");
        SetEnvironment("Hangfire__WorkerCount", "2");
        SetEnvironment("ImportProcessing__BatchSize", "2");
        SetEnvironment("ImportProcessing__MaxConcurrentImports", "2");
        SetEnvironment("Worker__HealthUrls", "http://127.0.0.1:0");
        SetEnvironment("Worker__ShutdownTimeoutSeconds", "5");
        SetEnvironment("Serilog__MinimumLevel__Default", "Warning");

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.MigrateAsync();
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        ClearEnvironment();
        if (_container is not null) await _container.DisposeAsync();
        if (Directory.Exists(StorageRoot)) Directory.Delete(StorageRoot, recursive: true);
    }

    private static void SetEnvironment(string key, string value) => Environment.SetEnvironmentVariable(key, value);

    private static void ClearEnvironment()
    {
        foreach (var key in new[]
                 {
                     "ConnectionStrings__HighVolumeDataImportDb", "ImportStorage__BasePath",
                     "Hangfire__QueueName", "Hangfire__Queues__0", "Hangfire__PollingIntervalSeconds",
                     "Hangfire__InvisibilityTimeoutMinutes", "Hangfire__WorkerCount",
                     "ImportProcessing__BatchSize", "ImportProcessing__MaxConcurrentImports",
                     "Worker__HealthUrls", "Worker__ShutdownTimeoutSeconds", "Serilog__MinimumLevel__Default"
                 })
        {
            Environment.SetEnvironmentVariable(key, null);
        }
    }
}
