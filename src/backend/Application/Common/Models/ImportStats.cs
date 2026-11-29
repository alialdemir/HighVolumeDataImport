namespace HighVolumeDataImport.Application.Common.Models;

/// <summary>Aggregate counters used by the management dashboard.</summary>
public sealed record ImportStats(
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
