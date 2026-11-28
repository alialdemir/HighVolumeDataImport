namespace HighVolumeDataImport.Domain.ValueObjects;

/// <summary>
/// Turkish national identifier (T.C. Kimlik Numarası) validation.
/// The algorithm is part of the domain because the same rule is used by
/// CSV validation and by consumers of the customer API.
/// </summary>
public static class TurkishNationalId
{
    public static bool IsValid(string? value)
    {
        if (value is null || value.Length != 11) return false;
        if (!value.All(char.IsAsciiDigit)) return false;
        if (value[0] == '0') return false;

        var digits = value.Select(c => c - '0').ToArray();
        var oddSum = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];
        var evenSum = digits[1] + digits[3] + digits[5] + digits[7];
        var tenth = (oddSum * 7 - evenSum) % 10;
        var eleventh = digits.Take(10).Sum() % 10;

        return tenth == digits[9] && eleventh == digits[10];
    }
}
