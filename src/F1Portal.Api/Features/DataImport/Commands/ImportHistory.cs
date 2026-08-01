using F1Portal.Api.Common.Integrations.F1Circuits;
using F1Portal.Api.Common.Integrations.Jolpica;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Circuits.Domain;
using F1Portal.Api.Features.Races.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace F1Portal.Api.Features.DataImport.Commands;

/// <summary>
/// Imports the full history — every circuit, race and race winner from 1950 onward.
/// Idempotent: re-running upserts in place and inserts no duplicates (AC-20).
/// </summary>
public static class ImportHistory
{
    private const int PageSize = JolpicaApiClient.MaxPageSize;

    public sealed record Command : IRequest<Response>;

    public sealed record Response(int Circuits, int CircuitsWithGeometry, int Races, int Winners);

    internal sealed class Handler(
        AppDbContext db,
        JolpicaApiClient jolpica,
        F1CircuitsClient f1Circuits,
        ILogger<Handler> logger) : IRequestHandler<Command, Response>
    {
        public async ValueTask<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            var circuitResult = await ImportCircuitsAsync(cancellationToken);
            var races = await ImportRacesAsync(cancellationToken);
            var winners = await ImportWinnersAsync(cancellationToken);

            return new Response(circuitResult.Total, circuitResult.WithGeometry, races, winners);
        }

        private async Task<(int Total, int WithGeometry)> ImportCircuitsAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<F1CircuitLocationDto> locations;

            try
            {
                locations = await f1Circuits.GetLocationsAsync(cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                // Track outlines are decorative; losing them must not fail the whole import.
                logger.LogWarning(exception, "Could not read f1-circuits locations; importing circuits without track geometry");
                locations = [];
            }

            var total = 0;
            var withGeometry = 0;
            var offset = 0;

            while (true)
            {
                var page = await jolpica.GetCircuitsPageAsync(offset, PageSize, cancellationToken);
                var dtos = page.MRData.CircuitTable.Circuits;

                if (dtos.Count == 0)
                {
                    break;
                }

                var ids = dtos.Select(dto => dto.CircuitId).ToList();
                var existing = await db.Circuits
                    .Where(circuit => ids.Contains(circuit.JolpicaCircuitId))
                    .ToDictionaryAsync(circuit => circuit.JolpicaCircuitId, cancellationToken);

                foreach (var dto in dtos)
                {
                    var latitude = JolpicaParsing.ToDouble(dto.Location?.Lat);
                    var longitude = JolpicaParsing.ToDouble(dto.Location?.Long);

                    if (!existing.TryGetValue(dto.CircuitId, out var circuit))
                    {
                        circuit = new Circuit { JolpicaCircuitId = dto.CircuitId, Name = dto.CircuitName };
                        db.Circuits.Add(circuit);
                    }

                    circuit.Name = dto.CircuitName;
                    circuit.Locality = dto.Location?.Locality;
                    circuit.Country = dto.Location?.Country;
                    circuit.Latitude = latitude;
                    circuit.Longitude = longitude;
                    circuit.Url = dto.Url;

                    if (circuit.TrackPath is null && locations.Count > 0)
                    {
                        await ApplyTrackGeometryAsync(circuit, locations, latitude, longitude, cancellationToken);
                    }

                    if (circuit.TrackPath is not null)
                    {
                        withGeometry++;
                    }

                    total++;
                }

                await db.SaveChangesAsync(cancellationToken);

                offset += PageSize;
                if (offset >= JolpicaParsing.ToInt(page.MRData.Total))
                {
                    break;
                }
            }

            logger.LogInformation(
                "Imported {CircuitCount} circuits, {GeometryCount} with track geometry", total, withGeometry);

            return (total, withGeometry);
        }

        private async Task ApplyTrackGeometryAsync(
            Circuit circuit,
            IReadOnlyList<F1CircuitLocationDto> locations,
            double latitude,
            double longitude,
            CancellationToken cancellationToken)
        {
            var match = F1CircuitsClient.FindNearest(locations, latitude, longitude);

            if (match is null)
            {
                logger.LogDebug("No track outline for circuit {CircuitId}; locator fallback will be used", circuit.JolpicaCircuitId);
                return;
            }

            try
            {
                var trackPath = await f1Circuits.GetTrackPathAsync(match.Id, cancellationToken);

                if (trackPath is not null)
                {
                    circuit.TrackPath = trackPath.Path;
                    circuit.TrackViewBox = trackPath.ViewBox;
                }
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning(exception, "Could not read track outline {DatasetId}", match.Id);
            }
        }

        private async Task<int> ImportRacesAsync(CancellationToken cancellationToken)
        {
            var circuitIds = await db.Circuits.ToDictionaryAsync(
                circuit => circuit.JolpicaCircuitId, circuit => circuit.Id, cancellationToken);

            var imported = 0;
            var offset = 0;

            while (true)
            {
                var page = await jolpica.GetRacesPageAsync(offset, PageSize, cancellationToken);
                var dtos = page.MRData.RaceTable.Races;

                if (dtos.Count == 0)
                {
                    break;
                }

                imported += await UpsertRacesAsync(dtos, circuitIds, cancellationToken);

                offset += PageSize;
                if (offset >= JolpicaParsing.ToInt(page.MRData.Total))
                {
                    break;
                }
            }

            logger.LogInformation("Imported {RaceCount} races", imported);
            return imported;
        }

        private async Task<int> UpsertRacesAsync(
            List<JolpicaRaceDto> dtos,
            Dictionary<string, int> circuitIds,
            CancellationToken cancellationToken)
        {
            var seasons = dtos.Select(dto => JolpicaParsing.ToInt(dto.Season)).Distinct().ToList();
            var existing = await db.Races
                .Where(race => seasons.Contains(race.Season))
                .ToDictionaryAsync(race => (race.Season, race.Round), cancellationToken);

            var imported = 0;

            foreach (var dto in dtos)
            {
                var season = JolpicaParsing.ToInt(dto.Season);
                var round = JolpicaParsing.ToInt(dto.Round);

                if (!circuitIds.TryGetValue(dto.Circuit.CircuitId, out var circuitId))
                {
                    logger.LogWarning(
                        "Skipping {Season} round {Round}: circuit {CircuitId} is not known", season, round, dto.Circuit.CircuitId);
                    continue;
                }

                if (!existing.TryGetValue((season, round), out var race))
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

        private async Task<int> ImportWinnersAsync(CancellationToken cancellationToken)
        {
            var references = new ReferenceDataWriter(db);
            var imported = 0;
            var offset = 0;

            while (true)
            {
                var page = await jolpica.GetWinnersPageAsync(offset, PageSize, cancellationToken);
                var dtos = page.MRData.RaceTable.Races;

                if (dtos.Count == 0)
                {
                    break;
                }

                imported += await UpsertWinnersAsync(dtos, references, cancellationToken);

                offset += PageSize;

                // Paginate on the reported total, not the number of races returned. This
                // endpoint pages over *result rows*, and a 1950s shared drive credits two
                // drivers with one win — so a full page of 100 results can collapse into
                // fewer than 100 races. Comparing races against the page size ends the loop
                // after the first page and silently imports a fraction of the winners.
                if (offset >= JolpicaParsing.ToInt(page.MRData.Total))
                {
                    break;
                }
            }

            logger.LogInformation("Imported {WinnerCount} race winners", imported);
            return imported;
        }

        private async Task<int> UpsertWinnersAsync(
            List<JolpicaRaceDto> dtos,
            ReferenceDataWriter references,
            CancellationToken cancellationToken)
        {
            var seasons = dtos.Select(dto => JolpicaParsing.ToInt(dto.Season)).Distinct().ToList();

            var raceIds = await db.Races
                .Where(race => seasons.Contains(race.Season))
                .Select(race => new { race.Id, race.Season, race.Round })
                .ToDictionaryAsync(race => (race.Season, race.Round), race => race.Id, cancellationToken);

            var existingWinners = await db.RaceWinners
                .Where(winner => raceIds.Values.Contains(winner.RaceId))
                .ToDictionaryAsync(winner => winner.RaceId, cancellationToken);

            var imported = 0;

            foreach (var dto in dtos)
            {
                var result = dto.Results?.FirstOrDefault();

                if (result is null)
                {
                    continue;
                }

                var season = JolpicaParsing.ToInt(dto.Season);
                var round = JolpicaParsing.ToInt(dto.Round);

                if (!raceIds.TryGetValue((season, round), out var raceId))
                {
                    continue;
                }

                var driverId = await references.EnsureDriverAsync(result.Driver, cancellationToken);
                var constructorId = await references.EnsureConstructorAsync(result.Constructor, cancellationToken);

                if (!existingWinners.TryGetValue(raceId, out var winner))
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
    }
}
