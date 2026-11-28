using System.Runtime.CompilerServices;
using System.Text;
using CsvHelper;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;

namespace HighVolumeDataImport.Infrastructure.Csv;

/// <summary>
/// Streaming CSV reader built on CsvHelper 34. Only one record is materialised at a time.
/// Malformed rows are tagged instead of aborting the import so they can be reported per row.
/// </summary>
public sealed class CsvHelperReader : ICsvReader
{
    private static readonly string[] RequiredHeaders =
        ["customerid", "firstname", "lastname", "nationalid", "email", "phone", "birthdate", "createddate"];

    public async Task<bool> HasValidHeaderAsync(Stream stream, CancellationToken cancellationToken)
    {
        PrepareStream(stream);
        using var csv = CsvReader.Create(stream, CreateOptions(), leaveOpen: true);
        if (!await csv.ReadAsync(cancellationToken)) return false;
        await csv.ReadHeaderAsync(cancellationToken);

        var headers = csv.Headers;
        if (headers is null || headers.Count == 0) return false;
        return RequiredHeaders.All(required => headers.Contains(required, StringComparer.OrdinalIgnoreCase));
    }

    public async IAsyncEnumerable<CustomerCsvRow> ReadAsync(
        Stream stream, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        PrepareStream(stream);
        var malformedRows = new HashSet<long>();
        var options = CreateOptions(record => malformedRows.Add(record.LineNumber));

        using var csv = CsvReader.Create(stream, options, leaveOpen: true);
        await foreach (var record in csv.GetRecordsAsync<CsvRecord>(cancellationToken).WithCancellation(cancellationToken))
        {
            var rowNumber = (int)csv.RowNumber;
            var raw = csv.RawRecord.ToString();
            yield return new CustomerCsvRow(
                rowNumber,
                record.CustomerId,
                record.FirstName,
                record.LastName,
                record.NationalId,
                record.Email,
                record.Phone,
                record.BirthDate,
                record.CreatedDate,
                raw.Length > 4000 ? raw[..4000] : raw,
                malformedRows.Contains(rowNumber));
        }
    }

    private static void PrepareStream(Stream stream)
    {
        if (stream.CanSeek) stream.Position = 0;
    }

    private static CsvReaderOptions CreateOptions(Action<CsvMalformedRecord>? onMalformedRecord = null) => new()
    {
        OnMalformedRecord = onMalformedRecord,
        HasHeader = true,
        Separator = ',',
        Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        NormalizeHeaderName = Normalize,
        MalformedData = CsvMalformedDataHandling.Recover,
        FieldCountMismatch = CsvFieldCountHandling.Allow,
        MissingField = CsvMissingFieldHandling.ReturnEmpty,
        TrimWhitespace = true,
        SkipEmptyLines = true,
        DetectSeparatorHint = false,
        BufferSize = 64 * 1024
    };

    private static string Normalize(string header) =>
        new string(header.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    private sealed class CsvRecord
    {
        [CsvColumn("Customer ID")]
        public string? CustomerId { get; set; }

        [CsvColumn("First Name")]
        public string? FirstName { get; set; }

        [CsvColumn("Last Name")]
        public string? LastName { get; set; }

        [CsvColumn("National ID")]
        public string? NationalId { get; set; }

        [CsvColumn("Email")]
        public string? Email { get; set; }

        [CsvColumn("Phone")]
        public string? Phone { get; set; }

        [CsvColumn("Birth Date")]
        public string? BirthDate { get; set; }

        [CsvColumn("Created Date")]
        public string? CreatedDate { get; set; }
    }
}
