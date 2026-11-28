using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Respawn;

namespace HighVolumeDataImport.Infrastructure.IntegrationTests;

[NonParallelizable]
public abstract class DatabaseTestBase
{
    private static Respawner? _respawner;

    protected static string ConnectionString => PostgresTestFixture.ConnectionString;

    protected static DbContextOptions<ApplicationDbContext> DbOptions { get; } =
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;

    [SetUp]
    public async Task ResetDatabaseAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        _respawner ??= await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"],
            TablesToIgnore = ["__EFMigrationsHistory"]
        });

        await _respawner.ResetAsync(connection);
    }

    protected static ApplicationDbContext CreateDb() => new(DbOptions);

    protected static IConfiguration CreateConfiguration() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:HighVolumeDataImportDb"] = ConnectionString
        })
        .Build();

    protected static ImportJob NewJob() => ImportJob.Create("customers.csv", "/storage/customers.csv", 1024);

    protected static Customer NewCustomer(int sequence, Guid jobId, string? email = null) => Customer.Create(
        $"CUST-{sequence:D9}",
        "Ayşe",
        "Yılmaz",
        ValidNationalId(sequence),
        email ?? $"customer{sequence}@example.com",
        email ?? $"customer{sequence}@example.com",
        "+905551234567",
        new DateOnly(1990, 1, 1),
        new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        jobId,
        sequence);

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
}
