namespace HighVolumeDataImport.Application.Common.Interfaces;

/// <summary>Streaming CSV reader. Never materialises more than one row at a time.</summary>
public interface ICsvReader
{
    Task<bool> HasValidHeaderAsync(Stream stream, CancellationToken cancellationToken);

    IAsyncEnumerable<CustomerCsvRow> ReadAsync(Stream stream, CancellationToken cancellationToken);
}
