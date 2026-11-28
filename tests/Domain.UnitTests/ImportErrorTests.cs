using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using Shouldly;

namespace HighVolumeDataImport.Domain.UnitTests;

[TestFixture]
public class ImportErrorTests
{
    private static readonly Guid JobId = Guid.NewGuid();

    [Test]
    public void Create_SetsAllDiagnosticFields()
    {
        var error = ImportError.Create(JobId, 42, ImportErrorType.Validation, "INVALID_EMAIL",
            "  Email formatı geçersiz.  ", "raw,row");

        error.ImportJobId.ShouldBe(JobId);
        error.RowNumber.ShouldBe(42);
        error.ErrorType.ShouldBe(ImportErrorType.Validation);
        error.ErrorCode.ShouldBe("INVALID_EMAIL");
        error.ErrorMessage.ShouldBe("Email formatı geçersiz.");
        error.RawData.ShouldBe("raw,row");
        error.CreatedAt.ShouldBeGreaterThan(DateTimeOffset.MinValue);
    }

    [Test]
    public void Create_TruncatesRawDataTo4000Characters()
    {
        var raw = new string('x', 4_500);

        var error = ImportError.Create(JobId, 1, ImportErrorType.Parse, "PARSE_ERROR", "bad row", raw);

        error.RawData!.Length.ShouldBe(4_000);
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Create_WithInvalidRowNumber_Throws(int rowNumber)
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            ImportError.Create(JobId, rowNumber, ImportErrorType.Validation, "CODE", "message"));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Create_WithEmptyCode_Throws(string code)
    {
        Should.Throw<ArgumentException>(() =>
            ImportError.Create(JobId, 1, ImportErrorType.Validation, code, "message"));
    }

    [Test]
    public void Create_WithEmptyJobId_Throws()
    {
        Should.Throw<ArgumentException>(() =>
            ImportError.Create(Guid.Empty, 1, ImportErrorType.Validation, "CODE", "message"));
    }
}
