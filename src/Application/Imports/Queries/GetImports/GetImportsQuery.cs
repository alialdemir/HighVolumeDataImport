using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Domain.Enums;

namespace HighVolumeDataImport.Application.Imports.Queries.GetImports;

public sealed record GetImportsQuery(int Page, int PageSize, ImportStatus? Status) : IRequest<PaginatedResult<ImportDto>>;

public sealed class GetImportsQueryHandler : IRequestHandler<GetImportsQuery, PaginatedResult<ImportDto>>
{
    private readonly IImportRepository _repository;

    public GetImportsQueryHandler(IImportRepository repository) => _repository = repository;

    public async Task<PaginatedResult<ImportDto>> Handle(GetImportsQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.ListAsync(request.Page, request.PageSize, request.Status, cancellationToken);
        return new PaginatedResult<ImportDto>(
            result.Items.Select(ImportMappings.ToDto).ToArray(),
            result.TotalCount,
            result.Page,
            result.PageSize);
    }
}

public sealed class GetImportsQueryValidator : FluentValidation.AbstractValidator<GetImportsQuery>
{
    public GetImportsQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 200);
    }
}
