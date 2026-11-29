using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Application.Imports;
using HighVolumeDataImport.Domain.Entities;

namespace HighVolumeDataImport.Application;

public static class ImportMappings
{
    public static ImportDto ToDto(ImportJob job) => new(
        job.Id,
        job.FileName,
        job.FileSize,
        job.Status,
        job.TotalRecords,
        job.ProcessedRecords,
        job.SuccessfulRecords,
        job.FailedRecords,
        job.DuplicateRecords,
        job.CurrentBatch,
        job.StartedAt,
        job.CompletedAt,
        job.CreatedAt,
        job.ErrorMessage);

    public static ImportSummaryDto ToSummary(ImportJob job)
    {
        var end = job.CompletedAt ?? DateTimeOffset.UtcNow;
        var seconds = job.StartedAt is null ? (double?)null : Math.Max(0, (end - job.StartedAt.Value).TotalSeconds);
        double? rate = seconds is > 0 ? job.ProcessedRecords / seconds.Value : null;
        double? progress = job.TotalRecords > 0
            ? Math.Clamp(100.0 * job.ProcessedRecords / job.TotalRecords, 0, 100)
            : null;

        return new ImportSummaryDto(
            job.Id,
            job.Status,
            job.TotalRecords,
            job.ProcessedRecords,
            job.SuccessfulRecords,
            job.FailedRecords,
            job.DuplicateRecords,
            job.CurrentBatch,
            job.StartedAt,
            job.CompletedAt,
            seconds,
            rate,
            progress,
            job.ErrorMessage);
    }

    public static ImportStatsDto ToDto(ImportStats stats) => new(
        stats.TotalImports,
        stats.CompletedImports,
        stats.ActiveImports,
        stats.PartiallyCompletedImports,
        stats.FailedImports,
        stats.CancelledImports,
        stats.TotalRecords,
        stats.ProcessedRecords,
        stats.SuccessfulRecords,
        stats.FailedRecords,
        stats.DuplicateRecords);

    public static ImportErrorDto ToDto(ImportError error) => new(
        error.Id,
        error.ImportJobId,
        error.RowNumber,
        error.ErrorType,
        error.ErrorCode,
        error.ErrorMessage,
        error.RawData,
        error.CreatedAt);

    public static CustomerDto ToDto(Customer customer) => new(
        customer.Id,
        customer.CustomerId,
        customer.FirstName,
        customer.LastName,
        customer.NationalId,
        MaskEmail(customer.Email),
        MaskPhone(customer.Phone),
        customer.BirthDate,
        customer.CreatedDate,
        customer.ImportedAt);

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 0) return "***";

        var local = email[..at];
        var visible = local.Length == 1 ? local : local[..2];
        return $"{visible}***{email[at..]}";
    }

    private static string? MaskPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return null;

        var value = phone.Trim();
        if (value.Length <= 5) return new string('•', value.Length);

        return $"{value[..3]}{new string('•', value.Length - 5)}{value[^2..]}";
    }
}
