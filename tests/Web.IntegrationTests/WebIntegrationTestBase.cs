extern alias WorkerAssembly;

using System.Text;
using HighVolumeDataImport.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using WorkerProgram = WorkerAssembly::Program;

namespace HighVolumeDataImport.Web.IntegrationTests;

[NonParallelizable]
public abstract class WebIntegrationTestBase
{
    [SetUp]
    public async Task ResetDatabaseAsync()
    {
        // Every test owns the shared container. Truncating both application and Hangfire
        // tables prevents jobs queued by earlier tests from being processed by a later
        // worker and polluting its counters with duplicate rows.
        await using var db = CreateDb();
        const string sql = """
            DO $$
            DECLARE target RECORD;
            BEGIN
              FOR target IN
                SELECT tablename FROM pg_tables
                WHERE schemaname = 'public' AND tablename <> '__EFMigrationsHistory'
              LOOP
                EXECUTE format('TRUNCATE TABLE public.%I RESTART IDENTITY CASCADE', target.tablename);
              END LOOP;

              -- Clear queued work only. Touching Hangfire's lock/schema tables would force a
              -- second schema installation and race with the next host's storage startup.
              IF to_regclass('hangfire.job') IS NOT NULL THEN
                TRUNCATE TABLE hangfire.jobqueue, hangfire.state, hangfire.jobparameter, hangfire.job
                  RESTART IDENTITY CASCADE;
              END IF;
            END $$;
            """;
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    protected static ApplicationDbContext CreateDb() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(WebTestFixture.ConnectionString)
            .Options);

    protected static WebApplicationFactory<Program> CreateApiFactory(
        IDictionary<string, string?>? overrides = null) =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(BuildSettings(overrides))));

    protected static WebApplicationFactory<WorkerProgram> CreateWorkerFactory(
        IDictionary<string, string?>? overrides = null) =>
        new WebApplicationFactory<WorkerProgram>()
            .WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(BuildSettings(overrides))));

    protected static MultipartFormDataContent CreateUploadContent(string csv, string fileName = "customers.csv")
    {
        var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(Encoding.UTF8.GetBytes(csv));
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/csv");
        form.Add(content, "file", fileName);
        return form;
    }

    protected static string ValidCsv(int rows)
    {
        var builder = new StringBuilder("Customer ID,First Name,Last Name,National ID,Email,Phone,Birth Date,Created Date\n");
        for (var i = 1; i <= rows; i++)
        {
            builder.Append($"CUST-{i:D9},Ayşe,Yılmaz,{ValidNationalId(i)},customer{i}@example.com,+905551234567,1990-01-01,2026-01-01T00:00:00Z\n");
        }

        return builder.ToString();
    }

    protected static string ValidNationalId(int sequence)
    {
        var oddPart = sequence / 10_000;
        var evenPart = sequence % 10_000;
        var oddDigits = new int[5];
        for (var i = 4; i >= 0; i--)
        {
            oddDigits[i] = 5 + oddPart % 5;
            oddPart /= 5;
        }

        var evenDigits = new int[4];
        for (var i = 3; i >= 0; i--)
        {
            evenDigits[i] = evenPart % 10;
            evenPart /= 10;
        }

        var digits = new[]
        {
            oddDigits[0], evenDigits[0], oddDigits[1], evenDigits[1], oddDigits[2],
            evenDigits[2], oddDigits[3], evenDigits[3], oddDigits[4]
        };
        var odd = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];
        var even = digits[1] + digits[3] + digits[5] + digits[7];
        var tenth = (odd * 7 - even) % 10;
        var eleventh = (digits.Sum() + tenth) % 10;

        return string.Concat(digits) + tenth.ToString() + eleventh.ToString();
    }

    private static Dictionary<string, string?> BuildSettings(IDictionary<string, string?>? overrides)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:HighVolumeDataImportDb"] = WebTestFixture.ConnectionString,
            ["ImportStorage:BasePath"] = WebTestFixture.StorageRoot,
            ["Hangfire:QueueName"] = "imports",
            ["Hangfire:Queues:0"] = "imports",
            ["Hangfire:PollingIntervalSeconds"] = "1",
            ["Hangfire:InvisibilityTimeoutMinutes"] = "5",
            ["Hangfire:WorkerCount"] = "2",
            ["ImportProcessing:BatchSize"] = "2",
            ["ImportProcessing:MaxConcurrentImports"] = "2",
            ["Worker:HealthUrls"] = "http://127.0.0.1:0",
            ["Worker:ShutdownTimeoutSeconds"] = "5",
            ["Serilog:MinimumLevel:Default"] = "Warning"
        };

        if (overrides is not null)
        {
            foreach (var (key, value) in overrides) settings[key] = value;
        }

        return settings;
    }
}
