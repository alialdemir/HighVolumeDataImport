using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Npgsql;
using NpgsqlTypes;

namespace HighVolumeDataImport.Infrastructure.Data.BulkImport;

/// <summary>
/// PostgreSQL COPY into a connection-local staging table, followed by one set-based INSERT.
/// A transaction covers COPY + merge; ON CONFLICT DO NOTHING makes replays safe.
/// </summary>
public sealed class PostgresCustomerBulkImporter : ICustomerBulkImporter
{
    private const string CopyCommand =
        "COPY customer_staging (customer_id, first_name, last_name, national_id, display_national_id, email, display_email, normalized_email, phone, display_phone, birth_date, created_date, row_number) FROM STDIN (FORMAT BINARY)";

    private const string CreateStagingCommand = """
        CREATE TEMP TABLE customer_staging (
            customer_id text NOT NULL,
            first_name text NOT NULL,
            last_name text NOT NULL,
            national_id text NOT NULL,
            display_national_id text NOT NULL,
            email text NOT NULL,
            display_email text NOT NULL,
            normalized_email text NOT NULL,
            phone text NULL,
            display_phone text NULL,
            birth_date date NULL,
            created_date timestamptz NOT NULL,
            row_number integer NOT NULL
        ) ON COMMIT DROP
        """;

    private const string MergeCommand = """
        INSERT INTO customers
            (customer_id, first_name, last_name, national_id, display_national_id,
             email, display_email, normalized_email, phone, display_phone,
             birth_date, created_date, imported_at, import_job_id, row_number)
        SELECT s.customer_id, s.first_name, s.last_name, s.national_id, s.display_national_id,
               s.email, s.display_email, s.normalized_email, s.phone, s.display_phone,
               s.birth_date, s.created_date, @imported_at, @import_job_id, s.row_number
        FROM customer_staging s
        WHERE NOT EXISTS (
            SELECT 1 FROM customers c
            WHERE c.customer_id = s.customer_id
               OR c.national_id = s.national_id
               OR c.normalized_email = s.normalized_email
        )
        ON CONFLICT DO NOTHING
        """;

    private readonly string _connectionString;

    public PostgresCustomerBulkImporter(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString(Shared.Services.Database)
            ?? throw new InvalidOperationException("Database connection string is missing.");
    }

    public async Task<BulkInsertResult> ImportAsync(
        Guid importJobId, IReadOnlyList<Customer> customers, CancellationToken cancellationToken)
    {
        if (customers.Count == 0) return new BulkInsertResult(0);

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using (var command = new NpgsqlCommand(CreateStagingCommand, connection, transaction))
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var writer = await connection.BeginBinaryImportAsync(CopyCommand, cancellationToken))
        {
            foreach (var customer in customers)
            {
                await writer.StartRowAsync(cancellationToken);
                await writer.WriteAsync(customer.CustomerId, NpgsqlDbType.Text, cancellationToken);
                await writer.WriteAsync(customer.FirstName, NpgsqlDbType.Text, cancellationToken);
                await writer.WriteAsync(customer.LastName, NpgsqlDbType.Text, cancellationToken);
                await writer.WriteAsync(customer.NationalId, NpgsqlDbType.Text, cancellationToken);
                await writer.WriteAsync(customer.DisplayNationalId, NpgsqlDbType.Text, cancellationToken);
                await writer.WriteAsync(customer.Email, NpgsqlDbType.Text, cancellationToken);
                await writer.WriteAsync(customer.DisplayEmail, NpgsqlDbType.Text, cancellationToken);
                await writer.WriteAsync(customer.NormalizedEmail, NpgsqlDbType.Text, cancellationToken);
                if (customer.Phone is null) await writer.WriteNullAsync(cancellationToken);
                else await writer.WriteAsync(customer.Phone, NpgsqlDbType.Text, cancellationToken);
                if (customer.DisplayPhone is null) await writer.WriteNullAsync(cancellationToken);
                else await writer.WriteAsync(customer.DisplayPhone, NpgsqlDbType.Text, cancellationToken);
                if (customer.BirthDate is null) await writer.WriteNullAsync(cancellationToken);
                else await writer.WriteAsync(customer.BirthDate.Value, NpgsqlDbType.Date, cancellationToken);
                await writer.WriteAsync(customer.CreatedDate, NpgsqlDbType.TimestampTz, cancellationToken);
                await writer.WriteAsync(customer.RowNumber, NpgsqlDbType.Integer, cancellationToken);
            }

            await writer.CompleteAsync(cancellationToken);
        }

        int inserted;
        await using (var command = new NpgsqlCommand(MergeCommand, connection, transaction))
        {
            command.Parameters.AddWithValue("imported_at", DateTimeOffset.UtcNow);
            command.Parameters.AddWithValue("import_job_id", importJobId);
            inserted = await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new BulkInsertResult(inserted);
    }
}
