using F1Portal.Api.Common.Integrations.Jolpica;
using F1Portal.Api.Common.Integrations.OpenF1;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Races.Domain;
using F1Portal.Api.Features.Standings.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace F1Portal.Api.Features.DataImport.Commands;

/// <summary>
/// Refreshes the current season: its races, its winners, and both championship tables.
/// Runs daily, because standings change every race weekend and the monthly history
/// refresh alone would leave them up to four races stale (spec FPL-002).
/// </summary>
public static class ImportCurrentSeason
{
    public sealed record Command(int? Season = null) : IRequest<Response>;

    public sealed record Response(
        int Season, int Races, int Winners, int DriverStandings, int ConstructorStandings, int TeamColours);

    internal sealed class Handler(
        AppDbContext db,
        JolpicaApiClient jolpica,
        OpenF1TeamClient openF1,
        TimeProvider timeProvider,
        ILogger<Handler> logger) : IRequestHandler<Command, Response>
    {
        public async ValueTask<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            var season = command.Season ?? await ResolveSeasonAsync(cancellationToken);
            var references = new ReferenceDataWriter(db);

            var races = await ImportRacesAsync(season, cancellationToken);
            var winners = await ImportWinnersAsync(season, references, cancellationToken);
            var driverStandings = await ImportDriverStandingsAsync(season, references, cancellationToken);
            var constructorStandings = await ImportConstructorStandingsAsync(season, references, cancellationToken);
            var teamColours = await ImportTeamColoursAsync(cancellationToken);

            logger.LogInformation(
                "Refreshed season {Season}: {Races} races, {Winners} winners, {DriverStandings} driver standings, {TeamColours} team colours",
                season, races, winners, driverStandings, teamColours);

            return new Response(season, races, winners, driverStandings, constructorStandings, teamColours);
        }

        /// <summary>
        /// The current season is the highest season present in the database, falling back to
        /// the calendar year on an empty database. See spec FPL-002: the calendar year alone
        /// names a season with no data in January, before a new calendar is published.
        /// </summary>
        private async Task<int> ResolveSeasonAsync(CancellationToken cancellationToken)
        {
            var stored = await db.Races
                .Select(race => (int?)race.Season)
                .MaxAsync(cancellationToken);

            return stored ?? timeProvider.GetUtcNow().Year;
        }

        private async Task<int> ImportRacesAsync(int season, CancellationToken cancellationToken)
        {
            var page = await jolpica.GetSeasonRacesAsync(season, cancellationToken);
            var dtos = page.MRData.RaceTable.Races;

            if (dtos.Count == 0)
            {
                return 0;
            }

            var circuitIds = await db.Circuits.ToDictionaryAsync(
                circuit => circuit.JolpicaCircuitId, circuit => circuit.Id, cancellationToken);

            var existing = await db.Races
                .Where(race => race.Season == season)
                .ToDictionaryAsync(race => race.Round, cancellationToken);

            var imported = 0;

            foreach (var dto in dtos)
            {
                var round = JolpicaParsing.ToInt(dto.Round);

                if (!circuitIds.TryGetValue(dto.Circuit.CircuitId, out var circuitId))
                {
                    logger.LogWarning(
                        "Skipping {Season} round {Round}: circuit {CircuitId} is not known", season, round, dto.Circuit.CircuitId);
                    continue;
                }

                if (!existing.TryGetValue(round, out var race))
                {
                    race = new Race { Season = season, Round = round, RaceName = dto.RaceName };
                    db.Races.Add(race);
                }

                race.RaceName = dto.RaceName;
                race.Url = dto.Url;
                race.CircuitId = circuitId;
                race.RaceDate = JolpicaParsing.ToDate(dto.Date);
                race.RaceStartUtc = JolpicaParsing.ToUtcInstant(dto.Date, dto.Time);
                race.FirstPracticeUtc = JolpicaParsing.ToUtcInstant(dto.FirstPractice);
                race.SecondPracticeUtc = JolpicaParsing.ToUtcInstant(dto.SecondPractice);
                race.ThirdPracticeUtc = JolpicaParsing.ToUtcInstant(dto.ThirdPractice);
                race.QualifyingUtc = JolpicaParsing.ToUtcInstant(dto.Qualifying);
                race.SprintQualifyingUtc = JolpicaParsing.ToUtcInstant(dto.SprintQualifying);
                race.SprintUtc = JolpicaParsing.ToUtcInstant(dto.Sprint);

                imported++;
            }

            await db.SaveChangesAsync(cancellationToken);
            return imported;
        }

        private async Task<int> ImportWinnersAsync(
            int season, ReferenceDataWriter references, CancellationToken cancellationToken)
        {
            var page = await jolpica.GetSeasonWinnersAsync(season, cancellationToken);
            var dtos = page.MRData.RaceTable.Races;

            var raceIds = await db.Races
                .Where(race => race.Season == season)
                .ToDictionaryAsync(race => race.Round, race => race.Id, cancellationToken);

            var existing = await db.RaceWinners
                .Where(winner => raceIds.Values.Contains(winner.RaceId))
                .ToDictionaryAsync(winner => winner.RaceId, cancellationToken);

            var imported = 0;

            foreach (var dto in dtos)
            {
                var result = dto.Results?.FirstOrDefault();
                var round = JolpicaParsing.ToInt(dto.Round);

                if (result is null || !raceIds.TryGetValue(round, out var raceId))
                {
                    continue;
                }

                var driverId = await references.EnsureDriverAsync(result.Driver, cancellationToken);
                var constructorId = await references.EnsureConstructorAsync(result.Constructor, cancellationToken);

                if (!existing.TryGetValue(raceId, out var winner))
                {
                    winner = new RaceWinner { RaceId = raceId };
                    db.RaceWinners.Add(winner);
                }

                winner.DriverId = driverId;
                winner.ConstructorId = constructorId;
                winner.Grid = JolpicaParsing.ToNullableInt(result.Grid);
                winner.Laps = JolpicaParsing.ToNullableInt(result.Laps);
                winner.TimeMillis = JolpicaParsing.ToNullableLong(result.Time?.Millis);
                winner.Status = result.Status;

                imported++;
            }

            await db.SaveChangesAsync(cancellationToken);
            return imported;
        }

        private async Task<int> ImportDriverStandingsAsync(
            int season, ReferenceDataWriter references, CancellationToken cancellationToken)
        {
            var response = await jolpica.GetDriverStandingsAsync(season, cancellationToken);
            var list = response.MRData.StandingsTable.StandingsLists.FirstOrDefault();
            var dtos = list?.DriverStandings ?? [];

            if (dtos.Count == 0)
            {
                return 0;
            }

            var round = JolpicaParsing.ToInt(list?.Round);

            // Standings are a snapshot, not an append-only log: replace the season wholesale so
            // a driver who leaves the championship cannot linger in the table.
            await db.DriverStandings.Where(standing => standing.Season == season).ExecuteDeleteAsync(cancellationToken);

            foreach (var dto in dtos)
            {
                var constructorDto = dto.Constructors.FirstOrDefault();

                if (constructorDto is null)
                {
                    continue;
                }

                db.DriverStandings.Add(new DriverStanding
                {
                    Season = season,
                    Round = round,
                    Position = JolpicaParsing.ToInt(dto.Position),
                    Points = JolpicaParsing.ToDecimal(dto.Points),
                    Wins = JolpicaParsing.ToInt(dto.Wins),
                    DriverId = await references.EnsureDriverAsync(dto.Driver, cancellationToken),
                    ConstructorId = await references.EnsureConstructorAsync(constructorDto, cancellationToken),
                });
            }

            await db.SaveChangesAsync(cancellationToken);
            return dtos.Count;
        }

        /// <summary>
        /// Applies official team colours from OpenF1, matched to Jolpica constructors by name.
        /// </summary>
        /// <remarks>
        /// Colours are presentation-only: a failure here must not fail the season refresh and
        /// leave the standings stale, so it is caught and logged rather than propagated.
        /// </remarks>
        private async Task<int> ImportTeamColoursAsync(CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<string, string> colours;

            try
            {
                colours = await openF1.GetTeamColoursAsync(cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning(exception, "Could not read team colours from OpenF1");
                return 0;
            }

            if (colours.Count == 0)
            {
                return 0;
            }

            var constructors = await db.Constructors.ToListAsync(cancellationToken);

            var idsByNormalizedName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var constructor in constructors)
            {
                idsByNormalizedName[TeamNameMatcher.Normalize(constructor.Name)] = constructor.JolpicaConstructorId;
                idsByNormalizedName[TeamNameMatcher.Normalize(constructor.JolpicaConstructorId)] = constructor.JolpicaConstructorId;
            }

            var byId = constructors.ToDictionary(constructor => constructor.JolpicaConstructorId);
            var applied = 0;

            foreach (var (teamName, colour) in colours)
            {
                var constructorId = TeamNameMatcher.Resolve(teamName, idsByNormalizedName);

                if (constructorId is null || !byId.TryGetValue(constructorId, out var constructor))
                {
                    logger.LogDebug("No Jolpica constructor matches OpenF1 team {TeamName}", teamName);
                    continue;
                }

                constructor.Colour = colour;
                applied++;
            }

            await db.SaveChangesAsync(cancellationToken);
            return applied;
        }

        private async Task<int> ImportConstructorStandingsAsync(
            int season, ReferenceDataWriter references, CancellationToken cancellationToken)
        {
            var response = await jolpica.GetConstructorStandingsAsync(season, cancellationToken);
            var list = response.MRData.StandingsTable.StandingsLists.FirstOrDefault();
            var dtos = list?.ConstructorStandings ?? [];

            if (dtos.Count == 0)
            {
                return 0;
            }

            var round = JolpicaParsing.ToInt(list?.Round);

            await db.ConstructorStandings.Where(standing => standing.Season == season).ExecuteDeleteAsync(cancellationToken);

            foreach (var dto in dtos)
            {
                db.ConstructorStandings.Add(new ConstructorStanding
                {
                    Season = season,
                    Round = round,
                    Position = JolpicaParsing.ToInt(dto.Position),
                    Points = JolpicaParsing.ToDecimal(dto.Points),
                    Wins = JolpicaParsing.ToInt(dto.Wins),
                    ConstructorId = await references.EnsureConstructorAsync(dto.Constructor, cancellationToken),
                });
            }

            await db.SaveChangesAsync(cancellationToken);
            return dtos.Count;
        }
    }
}
