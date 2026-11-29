using HighVolumeDataImport.Domain.Entities;
using Shouldly;

namespace HighVolumeDataImport.Domain.UnitTests;

[TestFixture]
public class CustomerTests
{
    private static readonly Guid JobId = Guid.NewGuid();
    private static readonly DateTimeOffset Created = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Test]
    public void Create_NormalizesNothingButPreservesSourceValues()
    {
        var customer = Customer.Create(
            "CUST-1", "Ayşe", "Yılmaz", "12345678950", "Ayse@Example.COM", "ayse@example.com",
            "+905551234567", new DateOnly(1990, 1, 1), Created, JobId, 7,
            importedAt: Created);

        customer.CustomerId.ShouldBe("CUST-1");
        customer.FirstName.ShouldBe("Ayşe");
        customer.LastName.ShouldBe("Yılmaz");
        customer.Email.ShouldBe("Ayse@Example.COM");
        customer.DisplayNationalId.ShouldBe("123••••••50");
        customer.DisplayEmail.ShouldBe("Ay***@Example.COM");
        customer.DisplayPhone.ShouldBe("+90••••••••67");
        customer.NormalizedEmail.ShouldBe("ayse@example.com");
        customer.BirthDate.ShouldBe(new DateOnly(1990, 1, 1));
        customer.ImportedAt.ShouldBe(Created);
        customer.ImportJobId.ShouldBe(JobId);
        customer.RowNumber.ShouldBe(7);
    }

    [Test]
    public void Create_WithoutImportedAt_UsesCurrentTime()
    {
        var before = DateTimeOffset.UtcNow;
        var customer = Customer.Create("C", "A", "B", "12345678950", "a@b.com", "a@b.com",
            null, null, Created, JobId, 1);
        var after = DateTimeOffset.UtcNow;

        customer.ImportedAt.ShouldBeGreaterThanOrEqualTo(before);
        customer.ImportedAt.ShouldBeLessThanOrEqualTo(after);
        customer.BirthDate.ShouldBeNull();
        customer.Phone.ShouldBeNull();
        customer.DisplayEmail.ShouldBe("a***@b.com");
        customer.DisplayPhone.ShouldBeNull();
    }
}
