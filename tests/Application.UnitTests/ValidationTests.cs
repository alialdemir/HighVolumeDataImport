using FluentValidation.Results;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Application.Common.Validation;
using HighVolumeDataImport.Application.Imports.Commands.UploadImport;
using Microsoft.Extensions.Options;
using Shouldly;

namespace HighVolumeDataImport.Application.UnitTests;

[TestFixture]
public class ValidationTests
{
    [Test]
    public void UploadValidator_AcceptsValidCsvUpload()
    {
        var validator = CreateUploadValidator();
        using var content = new MemoryStream([1]);

        var result = validator.Validate(new UploadImportCommand(content, "customers.csv", 1024));

        result.IsValid.ShouldBeTrue();
    }

    [TestCase("customers.xlsx")]
    [TestCase("../customers.csv")]
    [TestCase("folder\\customers.csv")]
    [TestCase("")]
    public void UploadValidator_RejectsUnsafeFileName(string fileName)
    {
        var validator = CreateUploadValidator();
        using var content = new MemoryStream([1]);

        var result = validator.Validate(new UploadImportCommand(content, fileName, 1024));

        result.IsValid.ShouldBeFalse();
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(513L * 1024 * 1024)]
    public void UploadValidator_RejectsInvalidSize(long size)
    {
        var validator = CreateUploadValidator();
        using var content = new MemoryStream([1]);

        var result = validator.Validate(new UploadImportCommand(content, "customers.csv", size));

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public void CsvRowValidator_AcceptsValidRowWithTurkishCharacters()
    {
        var validator = CreateRowValidator();
        var row = TestSupport.ValidRow(1, 1) with { FirstName = "Çiçek", LastName = "Öztürk" };

        validator.Validate(row).ShouldBeEmpty();
    }

    [Test]
    public void CsvRowValidator_ReportsMultipleMissingRequiredFields()
    {
        var validator = CreateRowValidator();
        var row = TestSupport.ValidRow(1, 1) with { CustomerId = null, FirstName = "", NationalId = null, Email = null };

        var errors = validator.Validate(row);

        errors.Count(e => e.Code == ValidationCodes.RequiredField).ShouldBeGreaterThanOrEqualTo(4);
    }

    [Test]
    public void CsvRowValidator_RejectsInvalidNationalId()
    {
        var validator = CreateRowValidator();

        var errors = validator.Validate(TestSupport.ValidRow(1, 1) with { NationalId = "12345678901" });

        errors.ShouldContain(e => e.Code == ValidationCodes.InvalidNationalId);
    }

    [Test]
    public void CsvRowValidator_RejectsInvalidEmail()
    {
        var validator = CreateRowValidator();

        var errors = validator.Validate(TestSupport.ValidRow(1, 1) with { Email = "not-an-email" });

        errors.ShouldContain(e => e.Code == ValidationCodes.InvalidEmail);
    }

    [Test]
    public void CsvRowValidator_RejectsInvalidPhone()
    {
        var validator = CreateRowValidator();

        var errors = validator.Validate(TestSupport.ValidRow(1, 1) with { Phone = "abc-123" });

        errors.ShouldContain(e => e.Code == ValidationCodes.InvalidPhone);
    }

    [Test]
    public void CsvRowValidator_AllowsEmptyOptionalPhoneAndBirthDate()
    {
        var validator = CreateRowValidator();
        var row = TestSupport.ValidRow(1, 1) with { Phone = " ", BirthDate = "" };

        validator.Validate(row).ShouldBeEmpty();
    }

    [TestCase("1990/01/01")]
    [TestCase("01.01.1990")]
    public void CsvRowValidator_AcceptsSupportedBirthDateFormats(string birthDate)
    {
        var validator = CreateRowValidator();

        validator.Validate(TestSupport.ValidRow(1, 1) with { BirthDate = birthDate }).ShouldBeEmpty();
    }

    [Test]
    public void CsvRowValidator_RejectsMalformedCreatedDate()
    {
        var validator = CreateRowValidator();

        var errors = validator.Validate(TestSupport.ValidRow(1, 1) with { CreatedDate = "yesterday" });

        errors.ShouldContain(e => e.Code == ValidationCodes.InvalidCreatedDate);
    }

    [Test]
    public void RowValueParser_NormalizesEmailWithTrimAndLowercase()
    {
        RowValueParser.NormalizeEmail("  Ayse@Example.COM  ").ShouldBe("ayse@example.com");
    }

    private static UploadImportCommandValidator CreateUploadValidator() =>
        new(Options.Create(TestSupport.Options()));

    private static ICsvRowValidator CreateRowValidator() => new CustomerCsvRowValidator();
}
