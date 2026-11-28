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

    public string Email { get; private set; } = null!;

    public string NormalizedEmail { get; private set; } = null!;

    public string? Phone { get; private set; }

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
            Email = email,
            NormalizedEmail = normalizedEmail,
            Phone = phone,
            BirthDate = birthDate,
            CreatedDate = createdDate,
            ImportJobId = importJobId,
            RowNumber = rowNumber,
            ImportedAt = importedAt ?? DateTimeOffset.UtcNow
        };
    }
}
