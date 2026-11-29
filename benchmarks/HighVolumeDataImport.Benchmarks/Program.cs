using System.Diagnostics;
using System.Text;
using System.Text.Json;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Application.Common.Validation;
using HighVolumeDataImport.Application.Imports.Services;
using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using HighVolumeDataImport.Infrastructure.Configuration;
using HighVolumeDataImport.Infrastructure.Csv;
using HighVolumeDataImport.Infrastructure.Data;
using HighVolumeDataImport.Infrastructure.Data.BulkImport;
using HighVolumeDataImport.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Testcontainers.PostgreSql;

if (args.Length == 0)
{
    PrintUsage();
    return 1;
}

var command = args[0].ToLowerInvariant();
var options = ParseOptions(args.Skip(1).ToArray());

try
{
    return command switch
    {
        "generate" => await GenerateAsync(options),
        "run" => await RunAsync(options),
        _ => UnknownCommand(command)
    };
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Benchmark failed: {ex}");
    return 2;
}

static int UnknownCommand(string command)
{
    Console.Error.WriteLine($"Unknown command: {command}");
    PrintUsage();
    return 1;
}

static void PrintUsage()
{
    Console.WriteLine("""
        Usage:
          dotnet run --project benchmarks/HighVolumeDataImport.Benchmarks -- generate --rows 1000000 --output artifacts/benchmarks/customers-1m.csv
          dotnet run --project benchmarks/HighVolumeDataImport.Benchmarks -- run --rows 1000000 --workers 1 --batch-size 5000 [--connection "Host=..."] [--output artifacts/benchmarks/results.json]

        `run` starts a disposable PostgreSQL container when --connection is omitted.
        Worker scenarios process an equal number of independent imports in parallel.
        """);
}

static async Task<int> GenerateAsync(Dictionary<string, string> options)
{
    var rows = GetInt(options, "rows", 1_000_000);
    var output = options.GetValueOrDefault("output", $"artifacts/benchmarks/customers-{rows}.csv");
    var prefix = options.GetValueOrDefault("prefix", "BENCH");

    var fullPath = Path.GetFullPath(output);
    Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

    var sw = Stopwatch.StartNew();
    await using (var writer = new StreamWriter(fullPath, append: false, new UTF8Encoding(false), 64 * 1024))
    {
        await writer.WriteLineAsync("Customer ID,First Name,Last Name,National ID,Email,Phone,Birth Date,Created Date");
        for (var i = 1; i <= rows; i++)
        {
            await writer.WriteLineAsync(string.Join(',',
                $"{prefix}-{i:D9}",
                i % 5 == 0 ? "Ayşe" : "Ali",
                i % 7 == 0 ? "Yılmaz" : "Demir",
                BuildValidTurkishId(i),
                $"{prefix.ToLowerInvariant()}.{i}@example.com",
                $"+90555{i:D7}",
                "1990-01-01",
                "2026-01-01T00:00:00Z"));
        }
    }

    sw.Stop();
    var size = new FileInfo(fullPath).Length;
    Console.WriteLine($"Generated {rows:N0} rows ({size / (1024.0 * 1024):F1} MB) in {sw.Elapsed.TotalSeconds:F2}s → {fullPath}");
    return 0;
}

static async Task<int> RunAsync(Dictionary<string, string> options)
{
    var rows = GetInt(options, "rows", 10_000);
    var workers = Math.Max(1, GetInt(options, "workers", 1));
    var batchSize = Math.Max(1, GetInt(options, "batch-size", 5_000));
    var output = options.GetValueOrDefault("output", "artifacts/benchmarks/results.json");

    PostgreSqlContainer? container = null;
    var connectionString = options.GetValueOrDefault("connection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        container = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("highvolume_bench")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();
        await container.StartAsync();
        connectionString = container.GetConnectionString();
    }

    try
    {
        var result = await RunScenarioAsync(connectionString, rows, workers, batchSize);
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        var fullPath = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllTextAsync(fullPath, json);

        Console.WriteLine($"rows={rows:N0} workers={workers} batch={batchSize:N0} " +
                          $"total={result.TotalElapsedSeconds:F2}s rate={result.RecordsPerSecond:N0}/s " +
                          $"peakWorkingSet={result.PeakWorkingSetMb:F1}MB customers={result.CustomersInDatabase:N0}");
        Console.WriteLine($"Results written to {fullPath}");
        return 0;
    }
    finally
    {
        if (container is not null) await container.DisposeAsync();
    }
}

static async Task<BenchmarkResult> RunScenarioAsync(string connectionString, int rows, int workers, int batchSize)
{
    var dbOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseNpgsql(connectionString)
        .Options;

    await using (var setupDb = new ApplicationDbContext(dbOptions))
    {
        await setupDb.Database.MigrateAsync();
    }

    var storageRoot = Path.Combine(Path.GetTempPath(), $"hvdi-bench-{Guid.NewGuid():N}");
    Directory.CreateDirectory(storageRoot);

    var storage = new LocalFileStorage(
        Options.Create(new StorageOptions { BasePath = storageRoot }),
        NullLogger<LocalFileStorage>.Instance);

    var configuration = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:HighVolumeDataImportDb"] = connectionString
        })
        .Build();

    var importOptions = new ImportOptions
    {
        BatchSize = batchSize,
        MaxConcurrentImports = workers,
        MaxFileSizeBytes = 512L * 1024 * 1024
    };

    var jobs = new List<(Guid Id, string Path, string Prefix)>();
    await using (var setupDb = new ApplicationDbContext(dbOptions))
    {
        for (var worker = 1; worker <= workers; worker++)
        {
            var prefix = $"W{worker}";
            var path = Path.Combine(storageRoot, $"{prefix}-{rows}.csv");
            // Each worker gets a disjoint NationalId range; the merge uses OR across
            // CustomerId/NationalId/Email, so colliding IDs would be skipped as duplicates.
            await GenerateCsvAsync(path, rows, prefix, worker - 1);
            var job = ImportJob.Create(Path.GetFileName(path), path, new FileInfo(path).Length);
            setupDb.ImportJobs.Add(job);
            jobs.Add((job.Id, path, prefix));
        }

        await setupDb.SaveChangesAsync();
    }

    var before = GC.GetTotalAllocatedBytes(precise: true);
    var elapsedByWorker = new double[workers];

    // Process.PeakWorkingSet64 returns 0 on macOS, so sample the live working set
    // throughout the run and keep the maximum. This works on Linux and macOS.
    using var samplingStop = new CancellationTokenSource();
    long peakWorkingSetBytes = 0;
    var sampler = Task.Run(async () =>
    {
        var process = Process.GetCurrentProcess();
        while (!samplingStop.IsCancellationRequested)
        {
            var workingSet = process.WorkingSet64;
            if (workingSet > peakWorkingSetBytes) peakWorkingSetBytes = workingSet;
            try { await Task.Delay(20, samplingStop.Token); }
            catch (OperationCanceledException) { break; }
        }
    });

    await Parallel.ForEachAsync(
        Enumerable.Range(0, workers),
        new ParallelOptions { MaxDegreeOfParallelism = workers },
        async (index, _) =>
        {
            var (id, _, _) = jobs[index];
            await using var db = new ApplicationDbContext(dbOptions);
            var processor = new ImportProcessor(
                db,
                new ImportRepository(db),
                new ImportStatisticsWriter(db),
                storage,
                new CsvHelperReader(),
                new CustomerCsvRowValidator(),
                new PostgresCustomerBulkImporter(configuration),
                new PostgresImportErrorWriter(configuration),
                new ImportConcurrencyLimiter(Options.Create(importOptions)),
                Options.Create(importOptions),
                NullLogger<ImportProcessor>.Instance);

            var sw = Stopwatch.StartNew();
            await processor.ProcessAsync(id, CancellationToken.None);
            sw.Stop();
            elapsedByWorker[index] = sw.Elapsed.TotalSeconds;
        });

    samplingStop.Cancel();
    await sampler;

    var totalElapsed = elapsedByWorker.Max();
    var allocatedMb = (GC.GetTotalAllocatedBytes(precise: true) - before) / (1024.0 * 1024);
    var peakWorkingSetMb = peakWorkingSetBytes / (1024.0 * 1024);
    var failedJobs = 0;
    var duplicates = 0;

    await using (var verifyDb = new ApplicationDbContext(dbOptions))
    {
        var customers = await verifyDb.Customers.CountAsync();
        var statuses = await verifyDb.ImportJobs
            .Where(j => jobs.Select(x => x.Id).Contains(j.Id))
            .Select(j => j.Status)
            .ToListAsync();
        failedJobs = statuses.Count(s => s != ImportStatus.Completed);
        duplicates = await verifyDb.Customers
            .GroupBy(c => c.NormalizedEmail)
            .CountAsync(g => g.Count() > 1);

        return new BenchmarkResult(
            DateTimeOffset.UtcNow,
            rows,
            workers,
            batchSize,
            totalElapsed,
            elapsedByWorker,
            rows * (double)workers / totalElapsed,
            peakWorkingSetMb,
            allocatedMb,
            customers,
            failedJobs,
            duplicates);
    }
}

static async Task GenerateCsvAsync(string path, int rows, string prefix, int workerIndex = 0)
{
    await using var writer = new StreamWriter(path, append: false, new UTF8Encoding(false), 64 * 1024);
    await writer.WriteLineAsync("Customer ID,First Name,Last Name,National ID,Email,Phone,Birth Date,Created Date");
    for (var i = 1; i <= rows; i++)
    {
        await writer.WriteLineAsync(string.Join(',',
            $"{prefix}-{i:D9}",
            i % 5 == 0 ? "Ayşe" : "Ali",
            i % 7 == 0 ? "Yılmaz" : "Demir",
            BuildValidTurkishId(i, workerIndex),
            $"{prefix.ToLowerInvariant()}.{i}@example.com",
            $"+90555{i:D7}",
            "1990-01-01",
            "2026-01-01T00:00:00Z"));
    }
}

static string BuildValidTurkishId(int sequence, int workerIndex = 0)
{
    // Odd positions are kept at 5-9 so the checksum stays positive. The worker index is
    // folded into the base-5 odd part so parallel scenarios never share a NationalId —
    // the set-based merge treats matching NationalIds as duplicates across imports.
    // Capacity: 5 base-5 digits hold up to 3124; 1M rows / 10K * 16 + 15 = 1615.
    const int workerSlots = 16;
    var oddPart = sequence / 10_000 * workerSlots + workerIndex;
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

static int GetInt(Dictionary<string, string> options, string key, int defaultValue) =>
    options.TryGetValue(key, out var value) && int.TryParse(value, out var parsed) ? parsed : defaultValue;

static Dictionary<string, string> ParseOptions(string[] args)
{
    var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < args.Length - 1; i += 2)
    {
        if (args[i].StartsWith("--", StringComparison.Ordinal))
            result[args[i][2..]] = args[i + 1];
    }

    return result;
}

internal sealed record BenchmarkResult(
    DateTimeOffset MeasuredAtUtc,
    int RowsPerImport,
    int Workers,
    int BatchSize,
    double TotalElapsedSeconds,
    double[] ElapsedSecondsByWorker,
    double RecordsPerSecond,
    double PeakWorkingSetMb,
    double AllocatedMb,
    long CustomersInDatabase,
    int FailedJobs,
    int DuplicateGroups);
