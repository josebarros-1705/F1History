using F1Portal.Api.Common.Caching;
using F1Portal.Api.Common.Persistence;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace F1Portal.Api.Features.Standings.Queries;

public static class GetConstructorStandings
{
    public sealed record Query(int? Season = null) : IRequest<Response>;

    public sealed record ConstructorStandingRow(
        int Position,
        string ConstructorId,
        string Name,
        string? Nationality,
        string? Colour,
        decimal Points,
        int Wins);

    public sealed record Response(
        int Season, int Round, IReadOnlyList<ConstructorStandingRow> Standings, bool IsPreviousSeason, DateTimeOffset? AsOf);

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
                $"standings:constructors:{season}",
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

            if (rows.Count == 0)
            {
                rows = await LoadAsync(season - 1, cancellationToken);

                if (rows.Count > 0)
                {
                    isPreviousSeason = true;
                    season -= 1;
                }
            }

            var round = await db.ConstructorStandings
                .Where(standing => standing.Season == season)
                .Select(standing => standing.Round)
                .FirstOrDefaultAsync(cancellationToken);

            var asOf = await freshness.GetLastSuccessfulImportAsync(cancellationToken);

            return new Response(season, round, rows, isPreviousSeason, asOf);
        }

        private async Task<List<ConstructorStandingRow>> LoadAsync(int season, CancellationToken cancellationToken) =>
            await db.ConstructorStandings
                .AsNoTracking()
                .Where(standing => standing.Season == season)
                .OrderBy(standing => standing.Position)
                .Select(standing => new ConstructorStandingRow(
                    standing.Position,
                    standing.Constructor!.JolpicaConstructorId,
                    standing.Constructor!.Name,
                    standing.Constructor!.Nationality,
                    standing.Constructor!.Colour,
                    standing.Points,
                    standing.Wins))
                .ToListAsync(cancellationToken);
    }
}
