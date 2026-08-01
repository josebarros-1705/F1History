using System.Text.Json.Serialization;

namespace F1Portal.Api.Common.Integrations.Jolpica;

public sealed record JolpicaLocationDto(
    [property: JsonPropertyName("lat")] string? Lat,
    [property: JsonPropertyName("long")] string? Long,
    [property: JsonPropertyName("locality")] string? Locality,
    [property: JsonPropertyName("country")] string? Country);

public sealed record JolpicaCircuitDto(
    [property: JsonPropertyName("circuitId")] string CircuitId,
    [property: JsonPropertyName("circuitName")] string CircuitName,
    [property: JsonPropertyName("url")] string? Url,
    [property: JsonPropertyName("Location")] JolpicaLocationDto? Location);

public sealed record JolpicaSessionDto(
    [property: JsonPropertyName("date")] string? Date,
    [property: JsonPropertyName("time")] string? Time);

public sealed record JolpicaConstructorDto(
    [property: JsonPropertyName("constructorId")] string ConstructorId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("nationality")] string? Nationality,
    [property: JsonPropertyName("url")] string? Url);

public sealed record JolpicaResultDriverDto(
    [property: JsonPropertyName("driverId")] string DriverId,
    [property: JsonPropertyName("givenName")] string GivenName,
    [property: JsonPropertyName("familyName")] string FamilyName,
    [property: JsonPropertyName("code")] string? Code,
    [property: JsonPropertyName("permanentNumber")] string? PermanentNumber,
    [property: JsonPropertyName("dateOfBirth")] string? DateOfBirth,
    [property: JsonPropertyName("nationality")] string? Nationality,
    [property: JsonPropertyName("url")] string? Url);

public sealed record JolpicaTimeDto(
    [property: JsonPropertyName("millis")] string? Millis,
    [property: JsonPropertyName("time")] string? Time);

public sealed record JolpicaResultDto(
    [property: JsonPropertyName("position")] string? Position,
    [property: JsonPropertyName("grid")] string? Grid,
    [property: JsonPropertyName("laps")] string? Laps,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("Driver")] JolpicaResultDriverDto Driver,
    [property: JsonPropertyName("Constructor")] JolpicaConstructorDto Constructor,
    [property: JsonPropertyName("Time")] JolpicaTimeDto? Time);

public sealed record JolpicaRaceDto(
    [property: JsonPropertyName("season")] string Season,
    [property: JsonPropertyName("round")] string Round,
    [property: JsonPropertyName("raceName")] string RaceName,
    [property: JsonPropertyName("url")] string? Url,
    [property: JsonPropertyName("date")] string Date,
    [property: JsonPropertyName("time")] string? Time,
    [property: JsonPropertyName("Circuit")] JolpicaCircuitDto Circuit,
    [property: JsonPropertyName("FirstPractice")] JolpicaSessionDto? FirstPractice,
    [property: JsonPropertyName("SecondPractice")] JolpicaSessionDto? SecondPractice,
    [property: JsonPropertyName("ThirdPractice")] JolpicaSessionDto? ThirdPractice,
    [property: JsonPropertyName("Qualifying")] JolpicaSessionDto? Qualifying,
    [property: JsonPropertyName("SprintQualifying")] JolpicaSessionDto? SprintQualifying,
    [property: JsonPropertyName("Sprint")] JolpicaSessionDto? Sprint,
    [property: JsonPropertyName("Results")] List<JolpicaResultDto>? Results);

public sealed record JolpicaRaceTableDto(
    [property: JsonPropertyName("Races")] List<JolpicaRaceDto> Races);

public sealed record JolpicaRacesMrData(
    [property: JsonPropertyName("total")] string Total,
    [property: JsonPropertyName("RaceTable")] JolpicaRaceTableDto RaceTable);

public sealed record JolpicaRacesResponse(
    [property: JsonPropertyName("MRData")] JolpicaRacesMrData MRData);

public sealed record JolpicaCircuitTableDto(
    [property: JsonPropertyName("Circuits")] List<JolpicaCircuitDto> Circuits);

public sealed record JolpicaCircuitsMrData(
    [property: JsonPropertyName("total")] string Total,
    [property: JsonPropertyName("CircuitTable")] JolpicaCircuitTableDto CircuitTable);

public sealed record JolpicaCircuitsResponse(
    [property: JsonPropertyName("MRData")] JolpicaCircuitsMrData MRData);

public sealed record JolpicaDriverStandingDto(
    [property: JsonPropertyName("position")] string? Position,
    [property: JsonPropertyName("points")] string? Points,
    [property: JsonPropertyName("wins")] string? Wins,
    [property: JsonPropertyName("Driver")] JolpicaResultDriverDto Driver,
    [property: JsonPropertyName("Constructors")] List<JolpicaConstructorDto> Constructors);

public sealed record JolpicaConstructorStandingDto(
    [property: JsonPropertyName("position")] string? Position,
    [property: JsonPropertyName("points")] string? Points,
    [property: JsonPropertyName("wins")] string? Wins,
    [property: JsonPropertyName("Constructor")] JolpicaConstructorDto Constructor);

public sealed record JolpicaStandingsListDto(
    [property: JsonPropertyName("season")] string Season,
    [property: JsonPropertyName("round")] string Round,
    [property: JsonPropertyName("DriverStandings")] List<JolpicaDriverStandingDto>? DriverStandings,
    [property: JsonPropertyName("ConstructorStandings")] List<JolpicaConstructorStandingDto>? ConstructorStandings);

public sealed record JolpicaStandingsTableDto(
    [property: JsonPropertyName("StandingsLists")] List<JolpicaStandingsListDto> StandingsLists);

public sealed record JolpicaStandingsMrData(
    [property: JsonPropertyName("total")] string Total,
    [property: JsonPropertyName("StandingsTable")] JolpicaStandingsTableDto StandingsTable);

public sealed record JolpicaStandingsResponse(
    [property: JsonPropertyName("MRData")] JolpicaStandingsMrData MRData);
