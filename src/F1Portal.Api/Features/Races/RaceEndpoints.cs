using F1Portal.Api.Common.Extensions;
using F1Portal.Api.Features.Races.Queries;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace F1Portal.Api.Features.Races;

public class RaceEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/races").WithTags("Races");

        group.MapGet("/", async (int? season, IMediator mediator, CancellationToken cancellationToken) =>
            TypedResults.Ok(await mediator.Send(new GetSeasonCalendar.Query(season), cancellationToken)))
            .WithName("GetSeasonCalendar")
            .WithSummary("Season race calendar with per-round state");

        group.MapGet("/next", async Task<Results<Ok<GetNextRace.Response>, NotFound>> (
            IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetNextRace.Query(), cancellationToken);
            return response is null ? TypedResults.NotFound() : TypedResults.Ok(response);
        })
        .WithName("GetNextRace")
        .WithSummary("The next race, or the most recent one once the season is over");
    }
}
