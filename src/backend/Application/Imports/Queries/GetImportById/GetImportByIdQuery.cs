using HighVolumeDataImport.Application.Common.Exceptions;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Domain.Entities;

namespace HighVolumeDataImport.Application.Imports.Queries.GetImportById;

public sealed record GetImportByIdQuery(Guid Id) : IRequest<ImportDto>;

public sealed class GetImportByIdQueryHandler : IRequestHandler<GetImportByIdQuery, ImportDto>
{
    private readonly IImportRepository _repository;

    public GetImportByIdQueryHandler(IImportRepository repository) => _repository = repository;

    public async Task<ImportDto> Handle(GetImportByIdQuery request, CancellationToken cancellationToken)
    {
        var job = await _repository.GetByIdAsync(request.Id, asNoTracking: true, cancellationToken);
        if (job is null) throw new NotFoundException(nameof(ImportJob), request.Id.ToString());
        return ImportMappings.ToDto(job);
    }
}
