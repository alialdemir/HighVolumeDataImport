using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Npgsql;
using NpgsqlTypes;

namespace HighVolumeDataImport.Infrastructure.Data.BulkImport;

public sealed class PostgresImportErrorWriter : IImportErrorWriter
{
    private const string CreateStagingCommand = """
        CREATE TEMP TABLE import_error_staging (
            import_job_id uuid NOT NULL,
            row_number integer NOT NULL,
            error_type integer NOT NULL,
            error_code text NOT NULL,
            error_message text NOT NULL,
            raw_data text NULL,
            created_at timestamptz NOT NULL
        ) ON COMMIT DROP
        """;

    private const string CopyCommand =
        "COPY import_error_staging (import_job_id, row_number, error_type, error_code, error_message, raw_data, created_at) FROM STDIN (FORMAT BINARY)";

    private const string MergeCommand = """
        INSERT INTO import_errors
            (import_job_id, row_number, error_type, error_code, error_message, raw_data, created_at)
        SELECT import_job_id, row_number, error_type, error_code, error_message, raw_data, created_at
        FROM import_error_staging
        ON CONFLICT (import_job_id, row_number, error_code) DO NOTHING
        """;

    private readonly string _connectionString;

    public PostgresImportErrorWriter(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString(Shared.Services.Database)
            ?? throw new InvalidOperationException("Database connection string is missing.");
    }

    public async Task WriteAsync(
        Guid importJobId, IReadOnlyList<ImportError> errors, CancellationToken cancellationToken)
    {
        if (errors.Count == 0) return;

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using (var command = new NpgsqlCommand(CreateStagingCommand, connection, transaction))
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var writer = await connection.BeginBinaryImportAsync(CopyCommand, cancellationToken))
        {
            foreach (var error in errors)
            {
                await writer.StartRowAsync(cancellationToken);
                await writer.WriteAsync(error.ImportJobId, NpgsqlDbType.Uuid, cancellationToken);
                await writer.WriteAsync(error.RowNumber, NpgsqlDbType.Integer, cancellationToken);
                await writer.WriteAsync((int)error.ErrorType, NpgsqlDbType.Integer, cancellationToken);
                await writer.WriteAsync(error.ErrorCode, NpgsqlDbType.Text, cancellationToken);
                await writer.WriteAsync(error.ErrorMessage, NpgsqlDbType.Text, cancellationToken);
                if (error.RawData is null) await writer.WriteNullAsync(cancellationToken);
                else await writer.WriteAsync(error.RawData, NpgsqlDbType.Text, cancellationToken);
                await writer.WriteAsync(error.CreatedAt, NpgsqlDbType.TimestampTz, cancellationToken);
            }

            await writer.CompleteAsync(cancellationToken);
        }

        await using (var command = new NpgsqlCommand(MergeCommand, connection, transaction))
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
