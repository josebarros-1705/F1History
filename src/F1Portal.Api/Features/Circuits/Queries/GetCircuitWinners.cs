using F1Portal.Api.Common.Caching;
using F1Portal.Api.Common.Persistence;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace F1Portal.Api.Features.Circuits;

public static class GetCircuitWinners
{
    public const int DefaultTake = 5;
    public const int MaxTake = 25;

    public sealed record Query(string CircuitId, int Take = DefaultTake) : IRequest<Response?>;

    public sealed record WinnerRow(
        int Season,
        int Round,
        string RaceName,
        DateOnly RaceDate,
        string DriverId,
        string GivenName,
        string FamilyName,
        string ConstructorName);

    public sealed record Response(string CircuitId, string CircuitName, int TotalRaces, IReadOnlyList<WinnerRow> Winners);

    public sealed class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(query => query.CircuitId).NotEmpty();
            RuleFor(query => query.Take).InclusiveBetween(1, MaxTake);
        }
    }

    internal sealed class Handler(AppDbContext db, HybridCache cache) : IRequestHandler<Query, Response?>
    {
        public async ValueTask<Response?> Handle(Query query, CancellationToken cancellationToken) =>
            await cache.GetOrCreateAsync(
                $"circuit-winners:{query.CircuitId}:{query.Take}",
                query,
                async (state, token) => await BuildAsync(state, token),
                new HybridCacheEntryOptions { Expiration = CacheTags.CircuitWinnersExpiration },
                [CacheTags.CircuitWinners],
                cancellationToken);

        private async Task<Response?> BuildAsync(Query query, CancellationToken cancellationToken)
        {
            var circuit = await db.Circuits
                .AsNoTracking()
                .Where(circuit => circuit.JolpicaCircuitId == query.CircuitId)
                .Select(circuit => new { circuit.Id, circuit.Name })
                .FirstOrDefaultAsync(cancellationToken);

            if (circuit is null)
            {
                return null;
            }

            var totalRaces = await db.Races.CountAsync(race => race.CircuitId == circuit.Id, cancellationToken);

            // Newest first, unlike Jolpica's oldest-first ordering. A circuit with fewer than
            // `take` winners simply returns fewer rows — never padded (AC-12, AC-13).
            var winners = await db.RaceWinners
                .AsNoTracking()
                .Where(winner => winner.Race!.CircuitId == circuit.Id)
                .OrderByDescending(winner => winner.Race!.Season)
                .ThenByDescending(winner => winner.Race!.Round)
                .Take(query.Take)
                .Select(winner => new WinnerRow(
                    winner.Race!.Season,
                    winner.Race!.Round,
                    winner.Race!.RaceName,
                    winner.Race!.RaceDate,
                    winner.Driver!.JolpicaDriverId,
                    winner.Driver!.GivenName,
                    winner.Driver!.FamilyName,
                    winner.Constructor!.Name))
                .ToListAsync(cancellationToken);

            return new Response(query.CircuitId, circuit.Name, totalRaces, winners);
        }
    }
}
