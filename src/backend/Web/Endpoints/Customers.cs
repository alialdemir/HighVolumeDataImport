using HighVolumeDataImport.Application.Imports;
using HighVolumeDataImport.Application.Imports.Queries.GetCustomers;

namespace HighVolumeDataImport.Web.Endpoints;

public sealed class Customers : IEndpointGroup
{
    public static string RoutePrefix => "/api/customers";

    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/", async Task<IResult> (
                ISender sender, int page, int pageSize, Guid? importJobId, string? search, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new GetCustomersQuery(
                    page == 0 ? 1 : page,
                    pageSize == 0 ? 50 : pageSize,
                    importJobId,
                    search), cancellationToken);
                return Results.Ok(result);
            })
            .Produces(StatusCodes.Status200OK)
            .WithName("GetCustomers");

        group.MapGet("/{customerId}", async Task<IResult> (string customerId, ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new GetCustomerByIdQuery(customerId), cancellationToken);
                return Results.Ok(result);
            })
            .Produces<CustomerDto>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("GetCustomerById");
    }
}
