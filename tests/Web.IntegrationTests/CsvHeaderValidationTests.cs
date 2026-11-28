using System.Text;
using HighVolumeDataImport.Infrastructure.Csv;
using Shouldly;

namespace HighVolumeDataImport.Web.IntegrationTests;

[TestFixture]
public sealed class CsvHeaderValidationTests
{
    [Test]
    public async Task HasValidHeaderAsync_AcceptsRequiredColumnsInAnyOrder()
    {
        const string csv = "Created Date,National ID,Customer ID,Last Name,Phone,Email,First Name,Birth Date\n" +
                           "2026-01-01T00:00:00Z,55555555550,CUST-1,Yılmaz,+905551234567,a@example.com,Ayşe,1990-01-01\n";
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));

        var valid = await new CsvHelperReader().HasValidHeaderAsync(stream, CancellationToken.None);

        valid.ShouldBeTrue();
    }

    [Test]
    public async Task HasValidHeaderAsync_RejectsMissingColumns()
    {
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("Customer ID,First Name\nCUST-1,Ayşe\n"));

        var valid = await new CsvHelperReader().HasValidHeaderAsync(stream, CancellationToken.None);

        valid.ShouldBeFalse();
    }
}
