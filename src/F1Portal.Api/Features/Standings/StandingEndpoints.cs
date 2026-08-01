using F1Portal.Api.Common.Extensions;
using F1Portal.Api.Features.Standings.Queries;
using Mediator;

namespace F1Portal.Api.Features.Standings;

public class StandingEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/standings").WithTags("Standings");

        group.MapGet("/drivers", async (int? season, IMediator mediator, CancellationToken cancellationToken) =>
            TypedResults.Ok(await mediator.Send(new GetDriverStandings.Query(season), cancellationToken)))
            .WithName("GetDriverStandings")
            .WithSummary("Full driver championship standings");

        group.MapGet("/constructors", async (int? season, IMediator mediator, CancellationToken cancellationToken) =>
            TypedResults.Ok(await mediator.Send(new GetConstructorStandings.Query(season), cancellationToken)))
            .WithName("GetConstructorStandings")
            .WithSummary("Full constructor championship standings");
    }
}
