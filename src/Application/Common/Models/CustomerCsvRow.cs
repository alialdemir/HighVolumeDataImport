namespace HighVolumeDataImport.Application.Common.Models;

/// <summary>
/// One parsed CSV record. Values remain strings so validation can report precise field errors.
/// </summary>
public sealed record CustomerCsvRow(
    int RowNumber,
    string? CustomerId,
    string? FirstName,
    string? LastName,
    string? NationalId,
    string? Email,
    string? Phone,
    string? BirthDate,
    string? CreatedDate,
    string RawData,
    bool HasParseError = false);
