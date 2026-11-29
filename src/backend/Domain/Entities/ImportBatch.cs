using HighVolumeDataImport.Domain.Common;
using HighVolumeDataImport.Domain.Enums;
using HighVolumeDataImport.Domain.Exceptions;

namespace HighVolumeDataImport.Domain.Entities;

/// <summary>
/// One committed unit of work. The unique (ImportJobId, BatchNumber) pair makes a
/// retried batch idempotent: a batch is never written twice.
/// </summary>
public sealed class ImportBatch : BaseEntity
{
    private ImportBatch()
    {
    }

    public Guid ImportJobId { get; private set; }

    public int BatchNumber { get; private set; }

    public int StartRow { get; private set; }

    public int EndRow { get; private set; }

    public int ProcessedRecords { get; private set; }

    public int SuccessfulRecords { get; private set; }

    public int FailedRecords { get; private set; }

    public ImportBatchStatus Status { get; private set; }

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public static ImportBatch Create(Guid importJobId, int batchNumber, int startRow, int endRow)
    {
        if (importJobId == Guid.Empty) throw new ArgumentException("Import job id is required.", nameof(importJobId));
        if (batchNumber <= 0) throw new ArgumentOutOfRangeException(nameof(batchNumber));
        if (startRow <= 0 || endRow < startRow) throw new ArgumentException("Invalid row range.", nameof(startRow));

        return new ImportBatch
        {
            ImportJobId = importJobId,
            BatchNumber = batchNumber,
            StartRow = startRow,
            EndRow = endRow,
            Status = ImportBatchStatus.Pending
        };
    }

    public void Start()
    {
        if (Status != ImportBatchStatus.Pending)
            throw new InvalidOperationException($"Batch {BatchNumber} cannot be started from state '{Status}'.");

        Status = ImportBatchStatus.Processing;
        StartedAt = DateTimeOffset.UtcNow;
    }

    public void Complete(int processed, int successful, int failed)
    {
        if (Status != ImportBatchStatus.Processing)
            throw new InvalidOperationException($"Batch {BatchNumber} cannot be completed from state '{Status}'.");

        ProcessedRecords = processed;
        SuccessfulRecords = successful;
        FailedRecords = failed;
        Status = ImportBatchStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void Fail()
    {
        if (Status is not (ImportBatchStatus.Pending or ImportBatchStatus.Processing))
            throw new InvalidOperationException($"Batch {BatchNumber} cannot be failed from state '{Status}'.");

        Status = ImportBatchStatus.Failed;
        CompletedAt = DateTimeOffset.UtcNow;
    }
}
