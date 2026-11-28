using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;

namespace HighVolumeDataImport.Application.Imports.Queries.GetImportErrors;

public sealed record GetImportErrorsQuery(Guid ImportJobId, int Page, int PageSize) : IRequest<PaginatedResult<ImportErrorDto>>;

public sealed class GetImportErrorsQueryHandler : IRequestHandler<GetImportErrorsQuery, PaginatedResult<ImportErrorDto>>
{
    private readonly IImportRepository _repository;

    public GetImportErrorsQueryHandler(IImportRepository repository) => _repository = repository;

    public async Task<PaginatedResult<ImportErrorDto>> Handle(GetImportErrorsQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.ListErrorsAsync(request.ImportJobId, request.Page, request.PageSize, cancellationToken);
        return new PaginatedResult<ImportErrorDto>(
            result.Items.Select(ImportMappings.ToDto).ToArray(),
            result.TotalCount,
            result.Page,
            result.PageSize);
    }
}

public sealed class GetImportErrorsQueryValidator : FluentValidation.AbstractValidator<GetImportErrorsQuery>
{
    public GetImportErrorsQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 200);
    }
}

/// <summary>Streams errors to the export endpoint without materialising the result set.</summary>
public sealed record GetImportErrorsExportQuery(Guid ImportJobId) : IRequest<IAsyncEnumerable<ImportErrorDto>>;

public sealed class GetImportErrorsExportQueryHandler : IRequestHandler<GetImportErrorsExportQuery, IAsyncEnumerable<ImportErrorDto>>
{
    private readonly IImportRepository _repository;

    public GetImportErrorsExportQueryHandler(IImportRepository repository) => _repository = repository;

    public Task<IAsyncEnumerable<ImportErrorDto>> Handle(GetImportErrorsExportQuery request, CancellationToken cancellationToken)
    {
        async IAsyncEnumerable<ImportErrorDto> Stream([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
        {
            await foreach (var error in _repository.StreamErrorsAsync(request.ImportJobId, ct).WithCancellation(ct))
            {
                yield return ImportMappings.ToDto(error);
            }
        }

        return Task.FromResult(Stream(cancellationToken));
    }
}
