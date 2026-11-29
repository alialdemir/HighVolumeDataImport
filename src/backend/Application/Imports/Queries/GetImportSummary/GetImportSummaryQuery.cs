using HighVolumeDataImport.Application.Common.Exceptions;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Domain.Entities;

namespace HighVolumeDataImport.Application.Imports.Queries.GetImportSummary;

public sealed record GetImportSummaryQuery(Guid Id) : IRequest<ImportSummaryDto>;

public sealed class GetImportSummaryQueryHandler : IRequestHandler<GetImportSummaryQuery, ImportSummaryDto>
{
    private readonly IImportRepository _repository;

    public GetImportSummaryQueryHandler(IImportRepository repository) => _repository = repository;

    public async Task<ImportSummaryDto> Handle(GetImportSummaryQuery request, CancellationToken cancellationToken)
    {
        var job = await _repository.GetByIdAsync(request.Id, asNoTracking: true, cancellationToken);
        if (job is null) throw new NotFoundException(nameof(ImportJob), request.Id.ToString());
        return ImportMappings.ToSummary(job);
    }
}
