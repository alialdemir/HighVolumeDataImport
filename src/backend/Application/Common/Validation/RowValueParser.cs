using System.Globalization;

namespace HighVolumeDataImport.Application.Common.Validation;

/// <summary>Shared parsing rules for CSV date/email fields, used by validation and insertion.</summary>
public static class RowValueParser
{
    private static readonly string[] DateFormats = ["yyyy-MM-dd", "yyyy/MM/dd", "dd.MM.yyyy", "dd/MM/yyyy"];

    public static string NormalizeEmail(string value) => value.Trim().ToLowerInvariant();

    public static bool TryParseBirthDate(string? value, out DateOnly birthDate)
    {
        birthDate = default;
        if (string.IsNullOrWhiteSpace(value)) return false;

        return DateOnly.TryParseExact(value.Trim(), DateFormats, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out birthDate);
    }

    public static bool TryParseCreatedDate(string? value, out DateTimeOffset createdDate)
    {
        createdDate = default;
        if (string.IsNullOrWhiteSpace(value)) return false;

        var text = value.Trim();
        if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out createdDate))
        {
            return true;
        }

        if (DateOnly.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            createdDate = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            return true;
        }

        return false;
    }
}
