using HighVolumeDataImport.Domain.Common;
using HighVolumeDataImport.Domain.Enums;

namespace HighVolumeDataImport.Domain.Entities;

public sealed class ImportError : BaseEntity
{
    private ImportError()
    {
    }

    public Guid ImportJobId { get; private set; }

    public int RowNumber { get; private set; }

    public ImportErrorType ErrorType { get; private set; }

    public string ErrorCode { get; private set; } = null!;

    public string ErrorMessage { get; private set; } = null!;

    public string? RawData { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static ImportError Create(
        Guid importJobId,
        int rowNumber,
        ImportErrorType errorType,
        string errorCode,
        string errorMessage,
        string? rawData = null)
    {
        if (importJobId == Guid.Empty) throw new ArgumentException("Import job id is required.", nameof(importJobId));
        if (rowNumber <= 0) throw new ArgumentOutOfRangeException(nameof(rowNumber), "Row number must be positive.");
        if (string.IsNullOrWhiteSpace(errorCode)) throw new ArgumentException("Error code is required.", nameof(errorCode));
        if (string.IsNullOrWhiteSpace(errorMessage)) throw new ArgumentException("Error message is required.", nameof(errorMessage));

        return new ImportError
        {
            ImportJobId = importJobId,
            RowNumber = rowNumber,
            ErrorType = errorType,
            ErrorCode = errorCode.Trim(),
            ErrorMessage = errorMessage.Trim(),
            RawData = rawData is null ? null : rawData.Length > 4000 ? rawData[..4000] : rawData,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
