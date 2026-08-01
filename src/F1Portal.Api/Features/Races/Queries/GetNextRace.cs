using F1Portal.Api.Common.Caching;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Races.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace F1Portal.Api.Features.Races.Queries;

/// <summary>
/// The homepage centerpiece. Encapsulates both the "which race is next" rule and the
/// season-over fallback so the client never computes either.
/// </summary>
public static class GetNextRace
{
    public sealed record Query : IRequest<Response?>;

    public sealed record Session(string Name, DateTimeOffset StartUtc);

    public sealed record CircuitInfo(
        string CircuitId,
        string Name,
        string? Locality,
        string? Country,
        double Latitude,
        double Longitude,
        string? TrackPath,
        string? TrackViewBox);

    public sealed record WinnerInfo(string GivenName, string FamilyName, string ConstructorName);

    public sealed record RaceInfo(
        int Season,
        int Round,
        string RaceName,
        DateOnly RaceDate,
        DateTimeOffset? RaceStartUtc,
        CircuitInfo Circuit,
        IReadOnlyList<Session> Sessions);

    public sealed record Response(bool IsFallback, RaceInfo Race, WinnerInfo? Winner, DateTimeOffset? AsOf);

    internal sealed class Handler(
        AppDbContext db,
        SeasonResolver seasonResolver,
        ImportFreshness freshness,
        TimeProvider timeProvider,
        HybridCache cache) : IRequestHandler<Query, Response?>
    {
        public async ValueTask<Response?> Handle(Query query, CancellationToken cancellationToken)
        {
            var season = await seasonResolver.GetCurrentSeasonAsync(cancellationToken);

            return await cache.GetOrCreateAsync(
                $"next-race:{season}",
                season,
                async (state, token) => await BuildAsync(state, token),
                new HybridCacheEntryOptions { Expiration = CacheTags.NextRaceExpiration },
                [CacheTags.NextRace],
                cancellationToken);
        }

        private async Task<Response?> BuildAsync(int season, CancellationToken cancellationToken)
        {
            var races = await db.Races
                .AsNoTracking()
                .Include(race => race.Circuit)
                .Where(race => race.Season == season)
                .OrderBy(race => race.Round)
                .ToListAsync(cancellationToken);

            if (races.Count == 0)
            {
                return null;
            }

            var now = timeProvider.GetUtcNow();
            var upcoming = races.FirstOrDefault(race => !RaceTiming.IsFinished(race, now));

            // Season over and no new calendar published: show the last race rather than nothing.
            var isFallback = upcoming is null;
            var race = upcoming ?? races.Last(race => RaceTiming.IsFinished(race, now));

            var winner = isFallback ? await LoadWinnerAsync(race.Id, cancellationToken) : null;
            var asOf = await freshness.GetLastSuccessfulImportAsync(cancellationToken);

            return new Response(isFallback, ToRaceInfo(race), winner, asOf);
        }

        private async Task<WinnerInfo?> LoadWinnerAsync(int raceId, CancellationToken cancellationToken) =>
            await db.RaceWinners
                .AsNoTracking()
                .Where(winner => winner.RaceId == raceId)
                .Select(winner => new WinnerInfo(
                    winner.Driver!.GivenName, winner.Driver!.FamilyName, winner.Constructor!.Name))
                .FirstOrDefaultAsync(cancellationToken);

        private static RaceInfo ToRaceInfo(Race race)
        {
            var circuit = race.Circuit!;

            return new RaceInfo(
                race.Season,
                race.Round,
                race.RaceName,
                race.RaceDate,
                race.RaceStartUtc,
                new CircuitInfo(
                    circuit.JolpicaCircuitId,
                    circuit.Name,
                    circuit.Locality,
                    circuit.Country,
                    circuit.Latitude,
                    circuit.Longitude,
                    circuit.TrackPath,
                    circuit.TrackViewBox),
                BuildSessions(race));
        }

        /// <summary>
        /// Lists only the sessions this weekend actually has — sprint weekends drop a practice
        /// session, and historical races have none at all (AC-8).
        /// </summary>
        private static List<Session> BuildSessions(Race race)
        {
            var candidates = new (string Name, DateTimeOffset? Start)[]
            {
                ("First Practice", race.FirstPracticeUtc),
                ("Second Practice", race.SecondPracticeUtc),
                ("Third Practice", race.ThirdPracticeUtc),
                ("Sprint Qualifying", race.SprintQualifyingUtc),
                ("Sprint", race.SprintUtc),
                ("Qualifying", race.QualifyingUtc),
                ("Race", race.RaceStartUtc),
            };

            return candidates
                .Where(candidate => candidate.Start.HasValue)
                .Select(candidate => new Session(candidate.Name, candidate.Start!.Value))
                .OrderBy(session => session.StartUtc)
                .ToList();
        }
    }
}
