using System.Runtime.CompilerServices;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HighVolumeDataImport.Application.UnitTests;

internal static class TestSupport
{
    internal static ImportOptions Options(int batchSize = 5000) => new()
    {
        BatchSize = batchSize,
        MaxConcurrentImports = 4,
        MaxFileSizeBytes = 512L * 1024 * 1024,
        AllowedExtensions = [".csv"]
    };

    internal static ImportJob NewProcessingJob() => WithStartedState(NewPendingJob());

    internal static ImportJob NewPendingJob() =>
        ImportJob.Create("customers.csv", "/storage/customers.csv", 1024);

    internal static string ValidNationalId(int sequence)
    {
        var oddPart = sequence / 10_000;
        var evenPart = sequence % 10_000;
        var oddDigits = new int[5];
        for (var i = 4; i >= 0; i--)
        {
            oddDigits[i] = 5 + oddPart % 5;
            oddPart /= 5;
        }

        var evenDigits = new int[4];
        for (var i = 3; i >= 0; i--)
        {
            evenDigits[i] = evenPart % 10;
            evenPart /= 10;
        }

        var digits = new[]
        {
            oddDigits[0], evenDigits[0], oddDigits[1], evenDigits[1], oddDigits[2],
            evenDigits[2], oddDigits[3], evenDigits[3], oddDigits[4]
        };
        var odd = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];
        var even = digits[1] + digits[3] + digits[5] + digits[7];
        var tenth = (odd * 7 - even) % 10;
        var eleventh = (digits.Sum() + tenth) % 10;
        return string.Concat(digits) + tenth.ToString() + eleventh.ToString();
    }

    internal static CustomerCsvRow ValidRow(
        int rowNumber,
        int sequence,
        string? customerId = null,
        string? nationalId = null,
        string? email = null) => new(
        rowNumber,
        customerId ?? $"CUST-{sequence:D9}",
        sequence % 2 == 0 ? "Ayşe" : "Ali",
        "Yılmaz",
        nationalId ?? ValidNationalId(sequence),
        email ?? $"customer{sequence}@example.com",
        "+905551234567",
        "1990-01-01",
        "2026-01-01T00:00:00Z",
        $"row-{rowNumber}");

    internal static IApplicationDbContext InMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"unit-{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(options);
    }

    internal static Mock<IApplicationDbContext> MockContext()
    {
        var mock = new Mock<IApplicationDbContext>();
        mock.SetupGet(c => c.ImportJobs).Returns(new Mock<DbSet<ImportJob>>().Object);
        mock.SetupGet(c => c.ImportBatches).Returns(new Mock<DbSet<ImportBatch>>().Object);
        mock.SetupGet(c => c.ImportErrors).Returns(new Mock<DbSet<ImportError>>().Object);
        mock.SetupGet(c => c.Customers).Returns(new Mock<DbSet<Customer>>().Object);
        mock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        return mock;
    }

    internal static async IAsyncEnumerable<T> ToAsyncEnumerable<T>(
        IEnumerable<T> items, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        foreach (var item in items)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return item;
        }

        await Task.CompletedTask;
    }

    internal static ILogger<T> Logger<T>() => NullLogger<T>.Instance;

    internal static ImportJob WithStartedState(ImportJob job)
    {
        job.Start();
        return job;
    }
}
