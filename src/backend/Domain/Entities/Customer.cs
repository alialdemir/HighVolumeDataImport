using HighVolumeDataImport.Domain.Common;

namespace HighVolumeDataImport.Domain.Entities;

/// <summary>
/// A validated customer record. Rows are inserted in bulk, not through EF change tracking.
/// </summary>
public sealed class Customer : BaseEntity
{
    private Customer()
    {
    }

    public string CustomerId { get; private set; } = null!;

    public string FirstName { get; private set; } = null!;

    public string LastName { get; private set; } = null!;

    public string NationalId { get; private set; } = null!;

    /// <summary>KVKK-safe value persisted at creation and returned by the API.</summary>
    public string DisplayNationalId { get; private set; } = null!;

    public string Email { get; private set; } = null!;

    /// <summary>KVKK-safe value persisted at creation and returned by the API.</summary>
    public string DisplayEmail { get; private set; } = null!;

    public string NormalizedEmail { get; private set; } = null!;

    public string? Phone { get; private set; }

    /// <summary>KVKK-safe value persisted at creation and returned by the API.</summary>
    public string? DisplayPhone { get; private set; }

    public DateOnly? BirthDate { get; private set; }

    public DateTimeOffset CreatedDate { get; private set; }

    public DateTimeOffset ImportedAt { get; private set; }

    public Guid ImportJobId { get; private set; }

    public int RowNumber { get; private set; }

    public static Customer Create(
        string customerId,
        string firstName,
        string lastName,
        string nationalId,
        string email,
        string normalizedEmail,
        string? phone,
        DateOnly? birthDate,
        DateTimeOffset createdDate,
        Guid importJobId,
        int rowNumber,
        DateTimeOffset? importedAt = null)
    {
        return new Customer
        {
            CustomerId = customerId,
            FirstName = firstName,
            LastName = lastName,
            NationalId = nationalId,
            DisplayNationalId = MaskNationalId(nationalId),
            Email = email,
            DisplayEmail = MaskEmail(email),
            NormalizedEmail = normalizedEmail,
            Phone = phone,
            DisplayPhone = MaskPhone(phone),
            BirthDate = birthDate,
            CreatedDate = createdDate,
            ImportJobId = importJobId,
            RowNumber = rowNumber,
            ImportedAt = importedAt ?? DateTimeOffset.UtcNow
        };
    }

    private static string MaskNationalId(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 4) return "••••••••••";
        return $"{value[..3]}••••••{value[^2..]}";
    }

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
