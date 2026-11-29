using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Infrastructure.Configuration;
using HighVolumeDataImport.Infrastructure.Csv;
using HighVolumeDataImport.Infrastructure.Data;
using HighVolumeDataImport.Infrastructure.Data.BulkImport;
using HighVolumeDataImport.Infrastructure.Jobs;
using HighVolumeDataImport.Infrastructure.Storage;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddInfrastructureServices(this IHostApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString(HighVolumeDataImport.Shared.Services.Database)
            ?? throw new InvalidOperationException($"Connection string '{HighVolumeDataImport.Shared.Services.Database}' is missing.");

        builder.Services.Configure<HangfireOptions>(builder.Configuration.GetSection(HangfireOptions.SectionName));
        builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));

        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString, sql => sql.EnableRetryOnFailure()));

        builder.Services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        builder.Services.AddScoped<IImportRepository, ImportRepository>();
        builder.Services.AddScoped<IImportStatsWriter, ImportStatisticsWriter>();
        builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
        builder.Services.AddSingleton<ICsvReader, CsvHelperReader>();
        builder.Services.AddScoped<ICustomerBulkImporter, PostgresCustomerBulkImporter>();
        builder.Services.AddScoped<IImportErrorWriter, PostgresImportErrorWriter>();

        builder.AddHangfireStorage(connectionString);
    }

    /// <summary>
    /// Shared Hangfire client/storage registration. The Hangfire Server is deliberately NOT
    /// registered here: only the Worker calls AddHangfireWorker().
    /// </summary>
    public static void AddHangfireStorage(this IHostApplicationBuilder builder, string connectionString)
    {
        var options = builder.Configuration.GetSection(HangfireOptions.SectionName).Get<HangfireOptions>()
                      ?? new HangfireOptions();

        builder.Services.AddHangfire(configuration => configuration
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(storage => storage.UseNpgsqlConnection(connectionString),
                new PostgreSqlStorageOptions
                {
                    QueuePollInterval = TimeSpan.FromSeconds(Math.Max(1, options.PollingIntervalSeconds)),
                    InvisibilityTimeout = TimeSpan.FromMinutes(Math.Max(1, options.InvisibilityTimeoutMinutes)),
                    DistributedLockTimeout = TimeSpan.FromSeconds(30),
                    PrepareSchemaIfNecessary = true
                }));

        builder.Services.AddSingleton<IBackgroundJobScheduler, HangfireJobScheduler>();
    }
}
