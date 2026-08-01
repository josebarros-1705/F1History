using F1Portal.Api.Common.Extensions;
using F1Portal.Api.Features.Drivers.Commands;
using F1Portal.Api.Features.Drivers.Queries;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace F1Portal.Api.Features.Drivers;

public class DriverEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/drivers").WithTags("Drivers");

        group.MapGet("/", async (int? page, int? pageSize, IMediator mediator, CancellationToken cancellationToken) =>
            TypedResults.Ok(await mediator.Send(new GetDrivers.Query(page ?? 1, pageSize ?? 20), cancellationToken)))
            .WithName("GetDrivers");

        group.MapGet("/{driverId}", async Task<Results<Ok<GetDriverById.Response>, NotFound>> (
            string driverId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetDriverById.Query(driverId), cancellationToken);
            return response is null ? TypedResults.NotFound() : TypedResults.Ok(response);
        })
        .WithName("GetDriverById");

        group.MapPost("/import", async (IMediator mediator, CancellationToken cancellationToken) =>
            TypedResults.Ok(await mediator.Send(new ImportDrivers.Command(), cancellationToken)))
            .WithName("ImportDrivers");

        group.MapPost("/import-photos", async (IMediator mediator, CancellationToken cancellationToken) =>
            TypedResults.Ok(await mediator.Send(new ImportDriverPhotos.Command(), cancellationToken)))
            .WithName("ImportDriverPhotos");
    }
}
