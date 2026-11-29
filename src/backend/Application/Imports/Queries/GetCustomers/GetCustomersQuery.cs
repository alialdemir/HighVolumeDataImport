using HighVolumeDataImport.Application.Common.Exceptions;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Domain.Entities;

namespace HighVolumeDataImport.Application.Imports.Queries.GetCustomers;

public sealed record GetCustomersQuery(int Page, int PageSize, Guid? ImportJobId, string? Search)
    : IRequest<PaginatedResult<CustomerDto>>;

public sealed class GetCustomersQueryHandler : IRequestHandler<GetCustomersQuery, PaginatedResult<CustomerDto>>
{
    private readonly IImportRepository _repository;

    public GetCustomersQueryHandler(IImportRepository repository) => _repository = repository;

    public async Task<PaginatedResult<CustomerDto>> Handle(GetCustomersQuery request, CancellationToken cancellationToken)
    {
        var result = await _repository.ListCustomersAsync(
            request.Page, request.PageSize, request.ImportJobId, request.Search, cancellationToken);
        return new PaginatedResult<CustomerDto>(
            result.Items.Select(ImportMappings.ToDto).ToArray(),
            result.TotalCount,
            result.Page,
            result.PageSize);
    }
}

public sealed class GetCustomersQueryValidator : FluentValidation.AbstractValidator<GetCustomersQuery>
{
    public GetCustomersQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 200);
        RuleFor(q => q.Search).MaximumLength(200);
    }
}

public sealed record GetCustomerByIdQuery(string CustomerId) : IRequest<CustomerDto>;

public sealed class GetCustomerByIdQueryHandler : IRequestHandler<GetCustomerByIdQuery, CustomerDto>
{
    private readonly IApplicationDbContext _db;

    public GetCustomerByIdQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CustomerDto> Handle(GetCustomerByIdQuery request, CancellationToken cancellationToken)
    {
        var customer = await _db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == request.CustomerId, cancellationToken);
        if (customer is null) throw new NotFoundException(nameof(Customer), request.CustomerId);
        return ImportMappings.ToDto(customer);
    }
}
