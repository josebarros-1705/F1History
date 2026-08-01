using F1Portal.Api.Common.Caching;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Races.Domain;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace F1Portal.Api.Features.Races.Queries;

public static class GetSeasonCalendar
{
    public sealed record Query(int? Season = null) : IRequest<Response>;

    public sealed record CalendarRace(
        int Round,
        string RaceName,
        string CircuitId,
        string CircuitName,
        string? Locality,
        string? Country,
        DateOnly RaceDate,
        DateTimeOffset? RaceStartUtc,
        string State,
        string? WinnerGivenName,
        string? WinnerFamilyName,
        string? WinnerConstructorName,
        string? TrackPath,
        string? TrackViewBox,
        bool IsSprintWeekend);

    public sealed record Response(int Season, IReadOnlyList<CalendarRace> Races, DateTimeOffset? AsOf);

    public sealed class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(query => query.Season)
                .InclusiveBetween(1950, 2100)
                .When(query => query.Season.HasValue);
        }
    }

    internal sealed class Handler(
        AppDbContext db,
        SeasonResolver seasonResolver,
        ImportFreshness freshness,
        TimeProvider timeProvider,
        HybridCache cache) : IRequestHandler<Query, Response>
    {
        public async ValueTask<Response> Handle(Query query, CancellationToken cancellationToken)
        {
            var season = query.Season ?? await seasonResolver.GetCurrentSeasonAsync(cancellationToken);

            return await cache.GetOrCreateAsync(
                $"calendar:{season}",
                season,
                async (state, token) => await BuildAsync(state, token),
                new HybridCacheEntryOptions { Expiration = CacheTags.CalendarExpiration },
                [CacheTags.Calendar],
                cancellationToken);
        }

        private async Task<Response> BuildAsync(int season, CancellationToken cancellationToken)
        {
            var races = await db.Races
                .AsNoTracking()
                .Where(race => race.Season == season)
                .OrderBy(race => race.Round)
                .Select(race => new
                {
                    race.Round,
                    race.RaceName,
                    race.RaceDate,
                    race.RaceStartUtc,
                    CircuitId = race.Circuit!.JolpicaCircuitId,
                    CircuitName = race.Circuit!.Name,
                    race.Circuit!.Locality,
                    race.Circuit!.Country,
                    race.Circuit!.TrackPath,
                    race.Circuit!.TrackViewBox,
                    IsSprintWeekend = race.SprintUtc != null,
                    WinnerGivenName = race.Winner!.Driver!.GivenName,
                    WinnerFamilyName = race.Winner!.Driver!.FamilyName,
                    WinnerConstructorName = race.Winner!.Constructor!.Name,
                })
                .ToListAsync(cancellationToken);

            var now = timeProvider.GetUtcNow();
            var nextAssigned = false;
            var items = new List<CalendarRace>(races.Count);

            foreach (var race in races)
            {
                var finished = race.RaceStartUtc is { } start
                    ? now >= start + RaceTiming.FinishThreshold
                    : race.RaceDate < DateOnly.FromDateTime(now.UtcDateTime);

                string state;

                if (finished)
                {
                    state = nameof(RaceState.Completed);
                }
                else if (!nextAssigned)
                {
                    state = nameof(RaceState.Next);
                    nextAssigned = true;
                }
                else
                {
                    state = nameof(RaceState.Upcoming);
                }

                items.Add(new CalendarRace(
                    race.Round,
                    race.RaceName,
                    race.CircuitId,
                    race.CircuitName,
                    race.Locality,
                    race.Country,
                    race.RaceDate,
                    race.RaceStartUtc,
                    state.ToLowerInvariant(),
                    race.WinnerGivenName,
                    race.WinnerFamilyName,
                    race.WinnerConstructorName,
                    race.TrackPath,
                    race.TrackViewBox,
                    race.IsSprintWeekend));
            }

            var asOf = await freshness.GetLastSuccessfulImportAsync(cancellationToken);

            return new Response(season, items, asOf);
        }
    }
}
