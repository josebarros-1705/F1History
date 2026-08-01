using F1Portal.Api.Common.Caching;
using F1Portal.Api.Common.Persistence;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace F1Portal.Api.Features.Standings.Queries;

public static class GetDriverStandings
{
    public sealed record Query(int? Season = null) : IRequest<Response>;

    public sealed record DriverStandingRow(
        int Position,
        string DriverId,
        string? Code,
        string GivenName,
        string FamilyName,
        string ConstructorId,
        string ConstructorName,
        string? ConstructorColour,
        decimal Points,
        int Wins);

    public sealed record Response(
        int Season, int Round, IReadOnlyList<DriverStandingRow> Standings, bool IsPreviousSeason, DateTimeOffset? AsOf);

    public sealed class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(query => query.Season).InclusiveBetween(1950, 2100).When(query => query.Season.HasValue);
        }
    }

    internal sealed class Handler(
        AppDbContext db,
        SeasonResolver seasonResolver,
        ImportFreshness freshness,
        HybridCache cache) : IRequestHandler<Query, Response>
    {
        public async ValueTask<Response> Handle(Query query, CancellationToken cancellationToken)
        {
            var season = query.Season ?? await seasonResolver.GetCurrentSeasonAsync(cancellationToken);

            return await cache.GetOrCreateAsync(
                $"standings:drivers:{season}",
                season,
                async (state, token) => await BuildAsync(state, token),
                new HybridCacheEntryOptions { Expiration = CacheTags.StandingsExpiration },
                [CacheTags.Standings],
                cancellationToken);
        }

        private async Task<Response> BuildAsync(int season, CancellationToken cancellationToken)
        {
            var rows = await LoadAsync(season, cancellationToken);
            var isPreviousSeason = false;

            // A season that has started but run no races has no standings yet; showing the
            // season just ended beats showing an empty table (AC-16).
            if (rows.Count == 0)
            {
                rows = await LoadAsync(season - 1, cancellationToken);

                if (rows.Count > 0)
                {
                    isPreviousSeason = true;
                    season -= 1;
                }
            }

            var round = await db.DriverStandings
                .Where(standing => standing.Season == season)
                .Select(standing => standing.Round)
                .FirstOrDefaultAsync(cancellationToken);

            var asOf = await freshness.GetLastSuccessfulImportAsync(cancellationToken);

            return new Response(season, round, rows, isPreviousSeason, asOf);
        }

        private async Task<List<DriverStandingRow>> LoadAsync(int season, CancellationToken cancellationToken) =>
            await db.DriverStandings
                .AsNoTracking()
                .Where(standing => standing.Season == season)
                .OrderBy(standing => standing.Position)
                .Select(standing => new DriverStandingRow(
                    standing.Position,
                    standing.Driver!.JolpicaDriverId,
                    standing.Driver!.Code,
                    standing.Driver!.GivenName,
                    standing.Driver!.FamilyName,
                    standing.Constructor!.JolpicaConstructorId,
                    standing.Constructor!.Name,
                    standing.Constructor!.Colour,
                    standing.Points,
                    standing.Wins))
                .ToListAsync(cancellationToken);
    }
}
