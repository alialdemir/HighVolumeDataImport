using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shouldly;

namespace HighVolumeDataImport.Infrastructure.IntegrationTests;

[TestFixture]
public sealed class SchemaMigrationTests : DatabaseTestBase
{
    [Test]
    public async Task ApplyMigrations_CreatesSchemaWithNoPendingChanges()
    {
        await using var db = CreateDb();

        (await db.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();
    }

    [Test]
    public async Task InitialMigration_CreatesUniqueIndexesForAllBusinessKeys()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand("""
            SELECT indexname FROM pg_indexes
            WHERE schemaname = 'public'
            ORDER BY indexname
            """, connection);
        var indexes = new List<string>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync()) indexes.Add(reader.GetString(0));
        }

        indexes.ShouldContain("IX_customers_customer_id");
        indexes.ShouldContain("IX_customers_national_id");
        indexes.ShouldContain("IX_customers_normalized_email");
        indexes.ShouldContain("IX_import_batches_import_job_id_batch_number");
        indexes.ShouldContain("IX_import_errors_import_job_id_row_number_error_code");
    }

    [Test]
    public async Task AddCustomerDisplayColumnsMigration_CreatesMaskedColumns()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand("""
            SELECT column_name FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'customers'
              AND column_name IN ('display_national_id', 'display_email', 'display_phone')
            ORDER BY column_name
            """, connection);
        var columns = new List<string>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync()) columns.Add(reader.GetString(0));
        }

        columns.ShouldBe(["display_email", "display_national_id", "display_phone"]);
    }

    [Test]
    public async Task InitialMigration_CreatesCascadingBatchAndErrorForeignKeys()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand("""
            SELECT constraint_name, delete_rule
            FROM information_schema.referential_constraints
            WHERE constraint_schema = 'public'
            ORDER BY constraint_name
            """, connection);
        var rules = new Dictionary<string, string>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync()) rules[reader.GetString(0)] = reader.GetString(1);
        }

        rules["FK_import_batches_import_jobs_import_job_id"].ShouldBe("CASCADE");
        rules["FK_import_errors_import_jobs_import_job_id"].ShouldBe("CASCADE");
    }
}
