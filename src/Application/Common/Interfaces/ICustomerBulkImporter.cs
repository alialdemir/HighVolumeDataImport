using HighVolumeDataImport.Domain.Entities;

namespace HighVolumeDataImport.Application.Common.Interfaces;

public sealed record BulkInsertResult(int InsertedRows);

/// <summary>
/// COPY-based bulk writer. Implementations must be idempotent so a replayed batch
/// never creates duplicate rows.
/// </summary>
public interface ICustomerBulkImporter
{
    Task<BulkInsertResult> ImportAsync(
        Guid importJobId,
        IReadOnlyList<Customer> customers,
        CancellationToken cancellationToken);
}
