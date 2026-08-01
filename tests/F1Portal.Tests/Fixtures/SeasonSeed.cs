using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Circuits;
using F1Portal.Api.Features.Circuits.Domain;
using F1Portal.Api.Features.Constructors;
using F1Portal.Api.Features.Drivers;
using F1Portal.Api.Features.Drivers.Domain;
using F1Portal.Api.Features.Races;
using F1Portal.Api.Features.Races.Domain;
using F1Portal.Api.Features.Standings;
using F1Portal.Api.Features.Standings.Domain;

namespace F1Portal.Tests.Fixtures;

/// <summary>
/// Builds a small, deterministic season so endpoint behaviour can be asserted without an
/// import. Race times are supplied by the test, since most rules turn on them.
/// </summary>
public static class SeasonSeed
{
    public static Circuit Circuit(string id, string name, double lat = 0, double lon = 0, string? trackPath = null) => new()
    {
        JolpicaCircuitId = id,
        Name = name,
        Latitude = lat,
        Longitude = lon,
        Locality = "Testville",
        Country = "Testlandia",
        TrackPath = trackPath,
        TrackViewBox = trackPath is null ? null : "0 0 1000 500",
    };

    public static Driver Driver(string id, string given, string family, string? code = null) => new()
    {
        JolpicaDriverId = id,
        GivenName = given,
        FamilyName = family,
        Code = code,
        Nationality = "Testlandia",
    };

    public static Constructor Constructor(string id, string name) => new()
    {
        JolpicaConstructorId = id,
        Name = name,
        Nationality = "Testlandia",
    };

    public static Race Race(
        int season, int round, Circuit circuit, DateTimeOffset? startUtc, string? name = null, bool isSprint = false) => new()
        {
            Season = season,
            Round = round,
            RaceName = name ?? $"Round {round} Grand Prix",
            Circuit = circuit,
            RaceDate = DateOnly.FromDateTime((startUtc ?? DateTimeOffset.UnixEpoch).UtcDateTime),
            RaceStartUtc = startUtc,
            QualifyingUtc = startUtc?.AddDays(-1),
            FirstPracticeUtc = startUtc?.AddDays(-2),
            SprintUtc = isSprint ? startUtc?.AddDays(-1).AddHours(-2) : null,
        };

    public static RaceWinner Winner(Race race, Driver driver, Constructor constructor) => new()
    {
        Race = race,
        Driver = driver,
        Constructor = constructor,
        Grid = 1,
        Laps = 60,
        Status = "Finished",
    };

    public static DriverStanding DriverStanding(
        int season, int round, int position, Driver driver, Constructor constructor, decimal points, int wins) => new()
        {
            Season = season,
            Round = round,
            Position = position,
            Driver = driver,
            Constructor = constructor,
            Points = points,
            Wins = wins,
        };

    public static ConstructorStanding ConstructorStanding(
        int season, int round, int position, Constructor constructor, decimal points, int wins) => new()
        {
            Season = season,
            Round = round,
            Position = position,
            Constructor = constructor,
            Points = points,
            Wins = wins,
        };

    public static ImportRun SuccessfulRun(ImportType importType, DateTimeOffset completedAt) => new()
    {
        ImportType = importType,
        StartedAtUtc = completedAt.AddMinutes(-1),
        CompletedAtUtc = completedAt,
        Succeeded = true,
    };
}
