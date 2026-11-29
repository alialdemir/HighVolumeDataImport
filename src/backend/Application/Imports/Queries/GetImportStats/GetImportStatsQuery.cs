using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Imports;
using HighVolumeDataImport.Domain.Entities;

namespace HighVolumeDataImport.Application.Imports.Queries.GetImportStats;

public sealed record GetImportStatsQuery : IRequest<ImportStatsDto>;

public sealed class GetImportStatsQueryHandler : IRequestHandler<GetImportStatsQuery, ImportStatsDto>
{
    private readonly IImportRepository _repository;

    public GetImportStatsQueryHandler(IImportRepository repository) => _repository = repository;

    public async Task<ImportStatsDto> Handle(GetImportStatsQuery request, CancellationToken cancellationToken)
    {
        var stats = await _repository.GetStatsAsync(ImportStatistics.LocalUserId, cancellationToken);
        return ImportMappings.ToDto(stats);
    }
}
