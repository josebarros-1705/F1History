using System.Globalization;
using System.Net.Http.Json;
using F1Portal.Api.Features.Drivers.Queries;

namespace F1Portal.Api.Common.Integrations.Jolpica;

/// <summary>
/// Jolpica-F1 access for races, circuits, results and standings.
/// </summary>
/// <remarks>
/// Deliberately separate from <see cref="JolpicaClient"/>: spec FPL-002
/// puts changes to the Drivers slice out of scope, so its client is left untouched rather
/// than generalised. Both point at the same base address.
/// </remarks>
public sealed class JolpicaApiClient(HttpClient httpClient)
{
    public const int MaxPageSize = 100;

    public Task<JolpicaRacesResponse> GetRacesPageAsync(int offset, int limit, CancellationToken cancellationToken) =>
        GetAsync<JolpicaRacesResponse>($"races.json?limit={limit}&offset={offset}", cancellationToken);

    public Task<JolpicaRacesResponse> GetSeasonRacesAsync(int season, CancellationToken cancellationToken) =>
        GetAsync<JolpicaRacesResponse>($"{season}/races.json?limit={MaxPageSize}", cancellationToken);

    public Task<JolpicaCircuitsResponse> GetCircuitsPageAsync(int offset, int limit, CancellationToken cancellationToken) =>
        GetAsync<JolpicaCircuitsResponse>($"circuits.json?limit={limit}&offset={offset}", cancellationToken);

    /// <summary>Race winners (position 1) across all seasons, paginated oldest-first.</summary>
    public Task<JolpicaRacesResponse> GetWinnersPageAsync(int offset, int limit, CancellationToken cancellationToken) =>
        GetAsync<JolpicaRacesResponse>($"results/1.json?limit={limit}&offset={offset}", cancellationToken);

    public Task<JolpicaRacesResponse> GetSeasonWinnersAsync(int season, CancellationToken cancellationToken) =>
        GetAsync<JolpicaRacesResponse>($"{season}/results/1.json?limit={MaxPageSize}", cancellationToken);

    public Task<JolpicaStandingsResponse> GetDriverStandingsAsync(int season, CancellationToken cancellationToken) =>
        GetAsync<JolpicaStandingsResponse>($"{season}/driverStandings.json?limit={MaxPageSize}", cancellationToken);

    public Task<JolpicaStandingsResponse> GetConstructorStandingsAsync(int season, CancellationToken cancellationToken) =>
        GetAsync<JolpicaStandingsResponse>($"{season}/constructorStandings.json?limit={MaxPageSize}", cancellationToken);

    private async Task<T> GetAsync<T>(string requestUri, CancellationToken cancellationToken)
    {
        var response = await httpClient.GetFromJsonAsync<T>(requestUri, cancellationToken);

        return response ?? throw new InvalidOperationException($"Jolpica-F1 returned an empty response for '{requestUri}'.");
    }
}

public static class JolpicaParsing
{
    public static int ToInt(string? value, int fallback = 0) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : fallback;

    public static int? ToNullableInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

    public static long? ToNullableLong(string? value) =>
        long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

    public static decimal ToDecimal(string? value) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0m;

    public static double ToDouble(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0d;

    public static DateOnly ToDate(string? value) =>
        DateOnly.TryParse(value, CultureInfo.InvariantCulture, out var parsed) ? parsed : default;

    /// <summary>
    /// Combines Jolpica's separate date and UTC time fields into a single instant.
    /// Returns null when either part is missing — historical races publish no start time.
    /// </summary>
    public static DateTimeOffset? ToUtcInstant(string? date, string? time)
    {
        if (string.IsNullOrWhiteSpace(date) || string.IsNullOrWhiteSpace(time))
        {
            return null;
        }

        return DateTimeOffset.TryParse(
            $"{date}T{time}",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out var parsed)
            ? parsed
            : null;
    }

    public static DateTimeOffset? ToUtcInstant(JolpicaSessionDto? session) =>
        session is null ? null : ToUtcInstant(session.Date, session.Time);
}
