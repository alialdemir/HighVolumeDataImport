using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Application.Common.Validation;
using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HighVolumeDataImport.Application.Imports.Services;

/// <summary>
/// Streaming CSV pipeline: read → validate → deduplicate → batch → bulk insert → counters.
/// Memory usage is bounded by BatchSize; a failed job resumes after the last committed batch.
/// </summary>
public sealed class ImportProcessor : IImportProcessor
{
    private readonly IApplicationDbContext _db;
    private readonly IImportRepository _repository;
    private readonly IImportStatsWriter _statsWriter;
    private readonly IFileStorage _fileStorage;
    private readonly ICsvReader _csvReader;
    private readonly ICsvRowValidator _rowValidator;
    private readonly ICustomerBulkImporter _bulkImporter;
    private readonly IImportErrorWriter _errorWriter;
    private readonly ImportConcurrencyLimiter _limiter;
    private readonly ImportOptions _options;
    private readonly ILogger<ImportProcessor> _logger;

    public ImportProcessor(
        IApplicationDbContext db,
        IImportRepository repository,
        IImportStatsWriter statsWriter,
        IFileStorage fileStorage,
        ICsvReader csvReader,
        ICsvRowValidator rowValidator,
        ICustomerBulkImporter bulkImporter,
        IImportErrorWriter errorWriter,
        ImportConcurrencyLimiter limiter,
        IOptions<ImportOptions> options,
        ILogger<ImportProcessor> logger)
    {
        _db = db;
        _repository = repository;
        _statsWriter = statsWriter;
        _fileStorage = fileStorage;
        _csvReader = csvReader;
        _rowValidator = rowValidator;
        _bulkImporter = bulkImporter;
        _errorWriter = errorWriter;
        _limiter = limiter;
        _options = options.Value;
        _logger = logger;
    }

    public async Task ProcessAsync(Guid importJobId, CancellationToken cancellationToken)
    {
        await _limiter.WaitAsync(cancellationToken);
        try
        {
            // Atomic claim: exactly one worker can process a given pending import.
            var job = await _repository.TryClaimAsync(importJobId, cancellationToken);
            if (job is null)
            {
                _logger.LogInformation("Import {ImportId} was already claimed or is not pending; skipping", importJobId);
                return;
            }

            try
            {
                await ProcessJobAsync(job, cancellationToken);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                await RequeueAsync(job, "Worker stopped because of a cancellation signal.", CancellationToken.None);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Import {ImportId} failed; requeueing from last committed batch", importJobId);
                await RequeueAsync(job, $"Processing error: {ex.Message}", CancellationToken.None);
                throw;
            }
        }
        finally
        {
            _limiter.Release();
        }
    }

    private async Task RequeueAsync(ImportJob job, string reason, CancellationToken token)
    {
        try
        {
            var status = await _repository.GetStatusAsync(job.Id, token);
            if (status == ImportStatus.Processing)
            {
                job.RequeueAfterInterruption(reason);
                await _statsWriter.ApplyAndSaveAsync(ImportStatistics.LocalUserId, token);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not requeue import {ImportId} after interruption", job.Id);
        }
    }

    private async Task ProcessJobAsync(ImportJob job, CancellationToken cancellationToken)
    {
        var lastCompletedRow = await _repository.GetLastCompletedRowAsync(job.Id, cancellationToken);
        if (lastCompletedRow > 0)
        {
            _logger.LogInformation("Import {ImportId} resuming after row {LastRow}", job.Id, lastCompletedRow);
        }

        var byCustomerId = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var byNationalId = new HashSet<string>(StringComparer.Ordinal);
        var byEmail = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var customers = new List<Customer>(_options.BatchSize);
        var errors = new List<ImportError>();
        var totalRows = 0;
        var batchNumber = 0;
        var batchStartRow = 0;
        var batchEndRow = 0;

        await using (var stream = await _fileStorage.OpenReadAsync(job.FilePath, cancellationToken))
        {
            await foreach (var row in _csvReader.ReadAsync(stream, cancellationToken).WithCancellation(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                totalRows++;
                batchEndRow = row.RowNumber;
                if (batchStartRow == 0) batchStartRow = row.RowNumber;

                if (row.RowNumber <= lastCompletedRow) continue;

                if (row.HasParseError)
                {
                    errors.Add(ImportError.Create(job.Id, row.RowNumber, ImportErrorType.Parse,
                        ValidationCodes.ParseError, "CSV row could not be parsed.", row.RawData));
                }

                var validationErrors = _rowValidator.Validate(row);
                if (validationErrors.Count > 0)
                {
                    foreach (var error in validationErrors)
                    {
                        errors.Add(ImportError.Create(job.Id, row.RowNumber, ImportErrorType.Validation,
                            error.Code, error.Message, row.RawData));
                    }
                }
                else
                {
                    var duplicateField = FindDuplicateField(row, byCustomerId, byNationalId, byEmail);
                    if (duplicateField is not null)
                    {
                        errors.Add(ImportError.Create(job.Id, row.RowNumber, ImportErrorType.Duplicate,
                            ValidationCodes.DuplicateInFile,
                            $"A record with this {duplicateField} value already exists in the same file.", row.RawData));
                    }
                    else if (TryCreateCustomer(row, job.Id, out var customer))
                    {
                        customers.Add(customer);
                    }
                    else
                    {
                        errors.Add(ImportError.Create(job.Id, row.RowNumber, ImportErrorType.Parse,
                            ValidationCodes.ParseError, "Date fields could not be parsed.", row.RawData));
                    }
                }

                if (customers.Count + errors.Count >= _options.BatchSize)
                {
                    // Check before committing: a cancellation that arrives while a batch is
                    // being assembled must not cause another batch to be written.
                    if (!await IsStillProcessingAsync(job, cancellationToken)) return;

                    await FlushAsync(job, customers, errors, ++batchNumber, batchStartRow, batchEndRow, cancellationToken);
                    batchStartRow = 0;
                }
            }
        }

        job.SetTotalRecords(totalRows);

        if (customers.Count > 0 || errors.Count > 0)
        {
            if (!await IsStillProcessingAsync(job, cancellationToken)) return;

            await FlushAsync(job, customers, errors, ++batchNumber, batchStartRow, batchEndRow, cancellationToken);
        }

        job.Complete(partiallyCompleted: job.FailedRecords > 0 || job.DuplicateRecords > 0);
        // Active -> Completed/PartiallyCompleted plus final counters.
        await _statsWriter.ApplyAndSaveAsync(ImportStatistics.LocalUserId, cancellationToken);

        _logger.LogInformation("Import {ImportId} finished with status {Status}: {Processed} rows, {Successful} inserted, {Failed} failed, {Duplicates} duplicates",
            job.Id, job.Status, job.ProcessedRecords, job.SuccessfulRecords, job.FailedRecords, job.DuplicateRecords);
    }

    private async Task<bool> IsStillProcessingAsync(ImportJob job, CancellationToken cancellationToken)
    {
        var status = await _repository.GetStatusAsync(job.Id, cancellationToken);
        if (status == ImportStatus.Processing) return true;

        _logger.LogInformation("Import {ImportId} stopped because its status changed to {Status}", job.Id, status);
        return false;
    }

    private async Task FlushAsync(
        ImportJob job,
        List<Customer> customers,
        List<ImportError> errors,
        int batchNumber,
        int startRow,
        int endRow,
        CancellationToken cancellationToken)
    {
        var batch = ImportBatch.Create(job.Id, batchNumber, startRow, endRow);
        batch.Start();

        var failedCount = errors.Count(e => e.ErrorType is ImportErrorType.Validation or ImportErrorType.Parse);
        var inFileDuplicates = errors.Count(e => e.ErrorCode == ValidationCodes.DuplicateInFile);
        var insertResult = await _bulkImporter.ImportAsync(job.Id, customers, cancellationToken);
        await _errorWriter.WriteAsync(job.Id, errors, cancellationToken);

        var duplicateCount = customers.Count - insertResult.InsertedRows;
        if (duplicateCount > 0)
        {
            var duplicateError = ImportError.Create(job.Id, startRow, ImportErrorType.Duplicate,
                ValidationCodes.DuplicateInDatabase,
                $"Skipped because {duplicateCount} records with the same CustomerId, NationalId, or Email already exist in the database.",
                null);
            await _errorWriter.WriteAsync(job.Id, [duplicateError], cancellationToken);
        }

        batch.Complete(customers.Count + failedCount + inFileDuplicates, insertResult.InsertedRows, failedCount);
        _db.ImportBatches.Add(batch);
        job.RecordBatch(
            processed: customers.Count + failedCount + inFileDuplicates,
            successful: insertResult.InsertedRows,
            failed: failedCount,
            duplicate: inFileDuplicates + duplicateCount,
            batchNumber);

        // Counters changed in this batch; persist the delta with the job.
        await _statsWriter.ApplyAndSaveAsync(ImportStatistics.LocalUserId, cancellationToken);

        customers.Clear();
        errors.Clear();
    }

    private static string? FindDuplicateField(
        CustomerCsvRow row,
        HashSet<string> byCustomerId,
        HashSet<string> byNationalId,
        HashSet<string> byEmail)
    {
        // Priority: CustomerId → NationalId → normalized Email. The first key that
        // already exists rejects the row; all three constraints remain unique in the DB.
        var customerId = row.CustomerId!.Trim();
        var nationalId = row.NationalId!.Trim();
        var email = RowValueParser.NormalizeEmail(row.Email!);

        if (byCustomerId.Contains(customerId)) return "CustomerId";
        if (byNationalId.Contains(nationalId)) return "NationalId";
        if (byEmail.Contains(email)) return "Email";

        byCustomerId.Add(customerId);
        byNationalId.Add(nationalId);
        byEmail.Add(email);
        return null;
    }

    private static bool TryCreateCustomer(CustomerCsvRow row, Guid importJobId, out Customer customer)
    {
        if (!RowValueParser.TryParseBirthDate(row.BirthDate, out var birthDate) ||
            !RowValueParser.TryParseCreatedDate(row.CreatedDate, out var createdDate))
        {
            customer = null!;
            return false;
        }

        customer = Customer.Create(
            row.CustomerId!.Trim(),
            row.FirstName!.Trim(),
            row.LastName!.Trim(),
            row.NationalId!.Trim(),
            row.Email!.Trim(),
            RowValueParser.NormalizeEmail(row.Email),
            string.IsNullOrWhiteSpace(row.Phone) ? null : row.Phone.Trim(),
            string.IsNullOrWhiteSpace(row.BirthDate) ? null : birthDate,
            createdDate,
            importJobId,
            row.RowNumber);

        return true;
    }
}
