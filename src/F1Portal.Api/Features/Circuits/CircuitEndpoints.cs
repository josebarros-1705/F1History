using F1Portal.Api.Common.Extensions;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace F1Portal.Api.Features.Circuits;

public class CircuitEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/circuits").WithTags("Circuits");

        group.MapGet("/{circuitId}/winners", async Task<Results<Ok<GetCircuitWinners.Response>, NotFound>> (
            string circuitId, int? take, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var query = new GetCircuitWinners.Query(circuitId, take ?? GetCircuitWinners.DefaultTake);
            var response = await mediator.Send(query, cancellationToken);

            return response is null ? TypedResults.NotFound() : TypedResults.Ok(response);
        })
        .WithName("GetCircuitWinners")
        .WithSummary("Most recent winners at a circuit, newest first");
    }
}
