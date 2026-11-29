using HighVolumeDataImport.Domain.Enums;

namespace HighVolumeDataImport.Application.Imports;

public sealed record ImportDto(
    Guid Id,
    string FileName,
    long FileSize,
    ImportStatus Status,
    int TotalRecords,
    int ProcessedRecords,
    int SuccessfulRecords,
    int FailedRecords,
    int DuplicateRecords,
    int CurrentBatch,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset CreatedAt,
    string? ErrorMessage);

public sealed record ImportSummaryDto(
    Guid Id,
    ImportStatus Status,
    int TotalRecords,
    int ProcessedRecords,
    int SuccessfulRecords,
    int FailedRecords,
    int DuplicateRecords,
    int CurrentBatch,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    double? DurationSeconds,
    double? RecordsPerSecond,
    double? ProgressPercent,
    string? ErrorMessage);

public sealed record ImportErrorDto(
    int Id,
    Guid ImportJobId,
    int RowNumber,
    ImportErrorType ErrorType,
    string ErrorCode,
    string ErrorMessage,
    string? RawData,
    DateTimeOffset CreatedAt);

/// <summary>
/// Contact fields carry the KVKK-safe display values persisted on the customer row.
/// Raw values stay in the database for search and uniqueness only.
/// </summary>
public sealed record CustomerDto(
    int Id,
    string CustomerId,
    string FirstName,
    string LastName,
    string NationalId,
    string Email,
    string? Phone,
    DateOnly? BirthDate,
    DateTimeOffset CreatedDate,
    DateTimeOffset ImportedAt);

public sealed record UploadImportResult(Guid ImportId, ImportStatus Status, string Message);

public sealed record ImportStatsDto(
    int TotalImports,
    int CompletedImports,
    int ActiveImports,
    int PartiallyCompletedImports,
    int FailedImports,
    int CancelledImports,
    long TotalRecords,
    long ProcessedRecords,
    long SuccessfulRecords,
    long FailedRecords,
    long DuplicateRecords);
