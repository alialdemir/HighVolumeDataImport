using HighVolumeDataImport.Domain.ValueObjects;
using Shouldly;

namespace HighVolumeDataImport.Domain.UnitTests;

[TestFixture]
public class TurkishNationalIdTests
{
    [TestCase("12345678950")]
    [TestCase("10000000078")]
    public void IsValid_WithValidCheckDigits_ReturnsTrue(string value)
    {
        TurkishNationalId.IsValid(value).ShouldBeTrue();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("1234567895")]
    [TestCase("123456789555")]
    [TestCase("02345678955")]
    [TestCase("1234567895A")]
    [TestCase("12345678951")]
    public void IsValid_WithInvalidValue_ReturnsFalse(string? value)
    {
        TurkishNationalId.IsValid(value).ShouldBeFalse();
    }
}
