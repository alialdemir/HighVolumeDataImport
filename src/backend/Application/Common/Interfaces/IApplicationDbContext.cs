using HighVolumeDataImport.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HighVolumeDataImport.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<ImportJob> ImportJobs { get; }

    DbSet<ImportBatch> ImportBatches { get; }

    DbSet<ImportError> ImportErrors { get; }

    DbSet<Customer> Customers { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
