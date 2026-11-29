using System.Runtime.CompilerServices;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HighVolumeDataImport.Infrastructure.Data;

public sealed class ImportRepository : IImportRepository
{
    private readonly ApplicationDbContext _db;

    public ImportRepository(ApplicationDbContext db) => _db = db;

    public Task<ImportJob?> GetByIdAsync(Guid id, bool asNoTracking, CancellationToken cancellationToken)
    {
        var query = asNoTracking ? _db.ImportJobs.AsNoTracking() : _db.ImportJobs.AsQueryable();
        return query.FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
    }

    public async Task<ImportJob?> TryClaimAsync(Guid id, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var claimed = await _db.ImportJobs
            .Where(j => j.Id == id && j.Status == ImportStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(j => j.Status, ImportStatus.Processing)
                .SetProperty(j => j.StartedAt, now)
                .SetProperty(j => j.CompletedAt, (DateTimeOffset?)null)
                .SetProperty(j => j.ErrorMessage, (string?)null)
                .SetProperty(j => j.UpdatedAt, now)
                .SetProperty(j => j.Version, j => j.Version + 1), cancellationToken);

        return claimed == 0 ? null : await GetByIdAsync(id, asNoTracking: false, cancellationToken);
    }

    public Task<ImportStatus?> GetStatusAsync(Guid id, CancellationToken cancellationToken) =>
        _db.ImportJobs.AsNoTracking()
            .Where(j => j.Id == id)
            .Select(j => (ImportStatus?)j.Status)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> GetLastCompletedRowAsync(Guid id, CancellationToken cancellationToken) =>
        _db.ImportBatches.AsNoTracking()
            .Where(b => b.ImportJobId == id && b.Status == ImportBatchStatus.Completed)
            .Select(b => b.EndRow)
            .DefaultIfEmpty()
            .MaxAsync(cancellationToken);

    public async Task<PaginatedResult<ImportJob>> ListAsync(
        int page, int pageSize, ImportStatus? status, CancellationToken cancellationToken)
    {
        var query = _db.ImportJobs.AsNoTracking().AsQueryable();
        if (status.HasValue) query = query.Where(j => j.Status == status.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(j => j.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedResult<ImportJob>(items, total, page, pageSize);
    }

    public async Task<PaginatedResult<Customer>> ListCustomersAsync(
        int page, int pageSize, Guid? importJobId, CancellationToken cancellationToken)
    {
        var query = _db.Customers.AsNoTracking().AsQueryable();
        if (importJobId.HasValue) query = query.Where(c => c.ImportJobId == importJobId.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedResult<Customer>(items, total, page, pageSize);
    }

    public async Task<PaginatedResult<ImportError>> ListErrorsAsync(
        Guid importJobId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _db.ImportErrors.AsNoTracking().Where(e => e.ImportJobId == importJobId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(e => e.RowNumber).ThenBy(e => e.ErrorCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedResult<ImportError>(items, total, page, pageSize);
    }

    public async IAsyncEnumerable<ImportError> StreamErrorsAsync(
        Guid importJobId, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var error in _db.ImportErrors.AsNoTracking()
                           .Where(e => e.ImportJobId == importJobId)
                           .OrderBy(e => e.RowNumber)
                           .AsAsyncEnumerable()
                           .WithCancellation(cancellationToken))
        {
            yield return error;
        }
    }

    public async Task DeleteBatchesAndErrorsAsync(Guid importJobId, CancellationToken cancellationToken)
    {
        await _db.ImportErrors.Where(e => e.ImportJobId == importJobId).ExecuteDeleteAsync(cancellationToken);
        await _db.ImportBatches.Where(b => b.ImportJobId == importJobId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> ListStalePendingIdsAsync(TimeSpan maxAge, CancellationToken cancellationToken)
    {
        return await _db.ImportJobs.AsNoTracking()
            .Where(j => j.Status == ImportStatus.Pending
                        && j.HangfireJobId == null
                        && j.CreatedAt < DateTimeOffset.UtcNow - maxAge)
            .Select(j => j.Id)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<bool> TryAssignJobIdAsync(Guid importJobId, string jobId, CancellationToken cancellationToken)
    {
        var updated = await _db.ImportJobs
            .Where(j => j.Id == importJobId && j.Status == ImportStatus.Pending && j.HangfireJobId == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(j => j.HangfireJobId, jobId)
                .SetProperty(j => j.Version, j => j.Version + 1), cancellationToken);

        return updated > 0;
    }
}
