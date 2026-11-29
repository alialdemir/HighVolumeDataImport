using HighVolumeDataImport.Application.Common.Exceptions;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Application.Imports;
using HighVolumeDataImport.Application.Imports.Queries.GetCustomers;
using HighVolumeDataImport.Application.Imports.Queries.GetImportById;
using HighVolumeDataImport.Application.Imports.Queries.GetImportErrors;
using HighVolumeDataImport.Application.Imports.Queries.GetImports;
using HighVolumeDataImport.Application.Imports.Queries.GetImportSummary;
using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using Moq;
using Shouldly;

namespace HighVolumeDataImport.Application.UnitTests;

[TestFixture]
public class QueryHandlerTests
{
    [Test]
    public async Task GetImportById_ReturnsMappedJob()
    {
        var job = TestSupport.NewPendingJob();
        var repository = new Mock<IImportRepository>();
        repository.Setup(r => r.GetByIdAsync(job.Id, true, It.IsAny<CancellationToken>())).ReturnsAsync(job);

        var result = await new GetImportByIdQueryHandler(repository.Object)
            .Handle(new GetImportByIdQuery(job.Id), CancellationToken.None);

        result.Id.ShouldBe(job.Id);
        result.FileName.ShouldBe("customers.csv");
        result.Status.ShouldBe(ImportStatus.Pending);
    }

    [Test]
    public async Task GetImportById_WithUnknownId_ThrowsNotFound()
    {
        var repository = new Mock<IImportRepository>();

        await Should.ThrowAsync<NotFoundException>(() =>
            new GetImportByIdQueryHandler(repository.Object)
                .Handle(new GetImportByIdQuery(Guid.NewGuid()), CancellationToken.None));
    }

    [Test]
    public async Task GetImports_MapsPageAndForwardsStatusFilter()
    {
        var job = TestSupport.NewPendingJob();
        var repository = new Mock<IImportRepository>();
        repository.Setup(r => r.ListAsync(
                2, 25, ImportStatus.Completed, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<ImportJob>([job], 1, 2, 25));

        var result = await new GetImportsQueryHandler(repository.Object)
            .Handle(new GetImportsQuery(2, 25, ImportStatus.Completed, null, null, null), CancellationToken.None);

        result.TotalCount.ShouldBe(1);
        result.Page.ShouldBe(2);
        result.Items.Single().Id.ShouldBe(job.Id);
        repository.Verify(r => r.ListAsync(
            2, 25, ImportStatus.Completed, null, null, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GetImportSummary_CalculatesProgressAndRate()
    {
        var job = TestSupport.NewProcessingJob();
        job.SetTotalRecords(10);
        job.RecordBatch(10, 10, 0, 0, 1);
        job.Complete();
        var repository = new Mock<IImportRepository>();
        repository.Setup(r => r.GetByIdAsync(job.Id, true, It.IsAny<CancellationToken>())).ReturnsAsync(job);

        var result = await new GetImportSummaryQueryHandler(repository.Object)
            .Handle(new GetImportSummaryQuery(job.Id), CancellationToken.None);

        result.Status.ShouldBe(ImportStatus.Completed);
        result.ProgressPercent.ShouldBe(100);
        result.RecordsPerSecond.ShouldNotBeNull();
        result.DurationSeconds.ShouldNotBeNull();
    }

    [Test]
    public async Task GetImportSummary_WithoutStartedAt_OmitsTimingMetrics()
    {
        var job = TestSupport.NewPendingJob();
        var repository = new Mock<IImportRepository>();
        repository.Setup(r => r.GetByIdAsync(job.Id, true, It.IsAny<CancellationToken>())).ReturnsAsync(job);

        var result = await new GetImportSummaryQueryHandler(repository.Object)
            .Handle(new GetImportSummaryQuery(job.Id), CancellationToken.None);

        result.DurationSeconds.ShouldBeNull();
        result.RecordsPerSecond.ShouldBeNull();
        result.ProgressPercent.ShouldBeNull();
    }

    [Test]
    public async Task GetImportErrors_MapsDiagnostics()
    {
        var jobId = Guid.NewGuid();
        var error = ImportError.Create(jobId, 7, ImportErrorType.Validation, "INVALID_EMAIL", "bad email", "raw");
        var repository = new Mock<IImportRepository>();
        repository.Setup(r => r.ListErrorsAsync(jobId, 1, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<ImportError>([error], 1, 1, 50));

        var result = await new GetImportErrorsQueryHandler(repository.Object)
            .Handle(new GetImportErrorsQuery(jobId, 1, 50), CancellationToken.None);

        result.Items.Single().ErrorCode.ShouldBe("INVALID_EMAIL");
        result.Items.Single().RowNumber.ShouldBe(7);
        result.TotalCount.ShouldBe(1);
    }

    [Test]
    public async Task GetImportErrorsExport_StreamsWithoutMaterialising()
    {
        var jobId = Guid.NewGuid();
        var errors = new[]
        {
            ImportError.Create(jobId, 1, ImportErrorType.Parse, "PARSE_ERROR", "bad row"),
            ImportError.Create(jobId, 2, ImportErrorType.Duplicate, "DUPLICATE_IN_FILE", "duplicate")
        };
        var repository = new Mock<IImportRepository>();
        repository.Setup(r => r.StreamErrorsAsync(jobId, It.IsAny<CancellationToken>()))
            .Returns((Guid jobIdArgument, CancellationToken token) => TestSupport.ToAsyncEnumerable(errors));

        var stream = await new GetImportErrorsExportQueryHandler(repository.Object)
            .Handle(new GetImportErrorsExportQuery(jobId), CancellationToken.None);
        var mapped = new List<ImportErrorDto>();
        await foreach (var item in stream) mapped.Add(item);

        mapped.Select(e => e.ErrorCode).ShouldBe(
            ["PARSE_ERROR", "DUPLICATE_IN_FILE"], ignoreOrder: false);
    }

    [Test]
    public async Task GetCustomers_MapsCustomerDtos()
    {
        var customer = CreateCustomer("CUST-1");
        var repository = new Mock<IImportRepository>();
        repository.Setup(r => r.ListCustomersAsync(1, 50, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<Customer>([customer], 1, 1, 50));

        var result = await new GetCustomersQueryHandler(repository.Object)
            .Handle(new GetCustomersQuery(1, 50, null, null), CancellationToken.None);

        result.Items.Single().CustomerId.ShouldBe("CUST-1");
        result.Items.Single().NationalId.ShouldBe(customer.DisplayNationalId);
        result.Items.Single().Email.ShouldBe(customer.DisplayEmail);
        result.Items.Single().Phone.ShouldBeNull();
    }

    [Test]
    public async Task GetCustomers_ReturnsPersistedDisplayPhone()
    {
        var customer = CreateCustomer("CUST-PHONE", "+905551234567");
        var repository = new Mock<IImportRepository>();
        repository.Setup(r => r.ListCustomersAsync(1, 50, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedResult<Customer>([customer], 1, 1, 50));

        var result = await new GetCustomersQueryHandler(repository.Object)
            .Handle(new GetCustomersQuery(1, 50, null, null), CancellationToken.None);

        result.Items.Single().Phone.ShouldBe(customer.DisplayPhone);
    }

    [Test]
    public async Task GetCustomerById_ReturnsCustomerFromContext()
    {
        var db = TestSupport.InMemoryContext();
        var customer = CreateCustomer("CUST-42");
        db.Customers.Add(customer);
        await db.SaveChangesAsync(CancellationToken.None);

        var result = await new GetCustomerByIdQueryHandler(db)
            .Handle(new GetCustomerByIdQuery("CUST-42"), CancellationToken.None);

        result.Id.ShouldBe(customer.Id);
        result.CustomerId.ShouldBe("CUST-42");
        result.NationalId.ShouldBe(customer.DisplayNationalId);
        result.Email.ShouldBe(customer.DisplayEmail);
    }

    [Test]
    public async Task GetCustomerById_WithUnknownId_ThrowsNotFound()
    {
        var db = TestSupport.InMemoryContext();

        await Should.ThrowAsync<NotFoundException>(() =>
            new GetCustomerByIdQueryHandler(db)
                .Handle(new GetCustomerByIdQuery("MISSING"), CancellationToken.None));
    }

    private static Customer CreateCustomer(string customerId, string? phone = null) => Customer.Create(
        customerId,
        "Ayşe",
        "Yılmaz",
        TestSupport.ValidNationalId(42),
        "A@Example.com",
        "a@example.com",
        phone,
        new DateOnly(1990, 1, 1),
        new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        Guid.NewGuid(),
        1);
}
