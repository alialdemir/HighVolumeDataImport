using HighVolumeDataImport.Domain.Enums;
using HighVolumeDataImport.Domain.Exceptions;

namespace HighVolumeDataImport.Domain.Entities;

/// <summary>
/// Aggregate root for a CSV import. All state transitions are guarded by domain rules,
/// so an invalid transition can never be persisted by a worker or an API client.
/// </summary>
public sealed class ImportJob
{
    private ImportJob()
    {
    }

    public Guid Id { get; private set; }

    public string FileName { get; private set; } = null!;

    public string FilePath { get; private set; } = null!;

    public long FileSize { get; private set; }

    public ImportStatus Status { get; private set; }

    public int TotalRecords { get; private set; }

    public int ProcessedRecords { get; private set; }

    public int SuccessfulRecords { get; private set; }

    public int FailedRecords { get; private set; }

    public int DuplicateRecords { get; private set; }

    public int CurrentBatch { get; private set; }

    public string? HangfireJobId { get; private set; }

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public string? ErrorMessage { get; private set; }

    /// <summary>Optimistic concurrency token. Also used to claim a job atomically.</summary>
    public int Version { get; private set; }

    public bool CanProcess => Status == ImportStatus.Pending;

    public static ImportJob Create(string fileName, string filePath, long fileSize)
    {
        if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("File name is required.", nameof(fileName));
        if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("File path is required.", nameof(filePath));
        if (fileSize <= 0) throw new ArgumentOutOfRangeException(nameof(fileSize), "File size must be positive.");

        var now = DateTimeOffset.UtcNow;
        return new ImportJob
        {
            Id = Guid.NewGuid(),
            FileName = fileName,
            FilePath = filePath,
            FileSize = fileSize,
            Status = ImportStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void SetHangfireJobId(string hangfireJobId)
    {
        if (string.IsNullOrWhiteSpace(hangfireJobId)) throw new ArgumentException("Hangfire job id is required.", nameof(hangfireJobId));
        HangfireJobId = hangfireJobId;
        Touch();
    }

    public void SetTotalRecords(int totalRecords)
    {
        if (totalRecords < 0) throw new ArgumentOutOfRangeException(nameof(totalRecords));
        if (Status is not (ImportStatus.Pending or ImportStatus.Processing))
        {
            throw new InvalidOperationException("Total records can only be set while the import is pending or processing.");
        }

        TotalRecords = totalRecords;
        Touch();
    }

    /// <summary>Atomically moves a pending job to Processing. Callers must persist with a concurrency token.</summary>
    public void Start()
    {
        EnsureStatus(ImportStatus.Pending, nameof(Start));
        Status = ImportStatus.Processing;
        StartedAt = DateTimeOffset.UtcNow;
        CompletedAt = null;
        ErrorMessage = null;
        Touch();
    }

    /// <summary>Accumulates counters from one successfully persisted batch.</summary>
    public void RecordBatch(int processed, int successful, int failed, int duplicate, int batchNumber)
    {
        EnsureStatus(ImportStatus.Processing, nameof(RecordBatch));
        if (processed < 0 || successful < 0 || failed < 0 || duplicate < 0)
            throw new ArgumentException("Batch counters cannot be negative.");

        ProcessedRecords += processed;
        SuccessfulRecords += successful;
        FailedRecords += failed;
        DuplicateRecords += duplicate;
        CurrentBatch = batchNumber;
        Touch();
    }

    public void Complete(bool partiallyCompleted = false)
    {
        EnsureStatus(ImportStatus.Processing, nameof(Complete));
        Status = partiallyCompleted ? ImportStatus.PartiallyCompleted : ImportStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
        ErrorMessage = null;
        Touch();
    }

    public void Fail(string errorMessage)
    {
        EnsureStatus(ImportStatus.Processing, nameof(Fail));
        if (string.IsNullOrWhiteSpace(errorMessage)) throw new ArgumentException("Error message is required.", nameof(errorMessage));

        Status = ImportStatus.Failed;
        ErrorMessage = errorMessage;
        CompletedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void Cancel()
    {
        if (Status is not (ImportStatus.Pending or ImportStatus.Processing))
            throw new InvalidImportStateException(Status, ImportStatus.Cancelled, nameof(Cancel));

        Status = ImportStatus.Cancelled;
        CompletedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    /// <summary>Re-queues a failed, cancelled or partially completed import with clean counters.</summary>
    /// <summary>
    /// Returns an interrupted job to the queue while keeping committed batches, so a retry
    /// can resume after the last committed row instead of reprocessing the whole file.
    /// </summary>
    public void RequeueAfterInterruption(string reason)
    {
        if (Status != ImportStatus.Processing)
            throw new InvalidImportStateException(Status, ImportStatus.Pending, nameof(RequeueAfterInterruption));

        Status = ImportStatus.Pending;
        ErrorMessage = string.IsNullOrWhiteSpace(reason) ? "İşlem yeniden kuyruğa alındı." : reason;
        Touch();
    }

    public void RequestRetry()
    {
        if (Status is not (ImportStatus.Failed or ImportStatus.Cancelled or ImportStatus.PartiallyCompleted))
            throw new InvalidImportStateException(Status, ImportStatus.Pending, nameof(RequestRetry));

        Status = ImportStatus.Pending;
        ProcessedRecords = 0;
        SuccessfulRecords = 0;
        FailedRecords = 0;
        DuplicateRecords = 0;
        CurrentBatch = 0;
        StartedAt = null;
        CompletedAt = null;
        ErrorMessage = null;
        HangfireJobId = null;
        Touch();
    }

    private void EnsureStatus(ImportStatus expected, string operation)
    {
        if (Status != expected)
            throw new InvalidImportStateException(Status, expected, operation);
    }

    private void Touch()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
        Version++;
    }
}
