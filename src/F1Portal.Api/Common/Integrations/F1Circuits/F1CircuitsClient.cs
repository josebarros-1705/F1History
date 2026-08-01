using System.Net;
using System.Net.Http.Json;

namespace F1Portal.Api.Common.Integrations.F1Circuits;

/// <summary>
/// Reads track outlines from the MIT-licensed bacinger/f1-circuits dataset.
/// </summary>
/// <remarks>
/// Pinned to a specific commit rather than tracking master, so an upstream change can never
/// silently alter imported geometry. Called only during import — never on a request path.
/// </remarks>
public sealed class F1CircuitsClient(HttpClient httpClient)
{
    /// <summary>Matching tolerance between Jolpica and f1-circuits coordinates.</summary>
    /// <remarks>
    /// Verified against the full 2026 calendar: every circuit matched its counterpart within
    /// 1.0 km, and the nearest neighbour was unambiguous in all 23 cases. 15 km leaves ample
    /// headroom for coordinate disagreement without risking a match to a different venue.
    /// </remarks>
    public const double MatchToleranceKm = 15d;

    public async Task<IReadOnlyList<F1CircuitLocationDto>> GetLocationsAsync(CancellationToken cancellationToken)
    {
        var locations = await httpClient.GetFromJsonAsync<List<F1CircuitLocationDto>>("f1-locations.json", cancellationToken);

        return locations ?? throw new InvalidOperationException("f1-circuits returned an empty locations document.");
    }

    /// <summary>Returns the track outline for a dataset id, or null when the file is absent.</summary>
    public async Task<TrackPath?> GetTrackPathAsync(string datasetId, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"circuits/{datasetId}.geojson", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var geoJson = await response.Content.ReadFromJsonAsync<F1CircuitGeoJsonDto>(cancellationToken);
        var coordinates = geoJson?.Features.FirstOrDefault()?.Geometry?.Coordinates;

        return coordinates is null ? null : TrackPathBuilder.Build(coordinates);
    }

    /// <summary>
    /// Finds the dataset entry closest to the given coordinates, within
    /// <see cref="MatchToleranceKm"/>. Returns null when no circuit is close enough — the
    /// caller then leaves the track path unset and the UI falls back to a coordinate locator.
    /// </summary>
    public static F1CircuitLocationDto? FindNearest(
        IReadOnlyList<F1CircuitLocationDto> locations,
        double latitude,
        double longitude)
    {
        F1CircuitLocationDto? nearest = null;
        var nearestDistance = double.MaxValue;

        foreach (var location in locations)
        {
            var distance = TrackPathBuilder.DistanceKm(latitude, longitude, location.Lat, location.Lon);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = location;
            }
        }

        return nearestDistance <= MatchToleranceKm ? nearest : null;
    }
}
