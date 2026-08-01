using System.Text.Json.Serialization;

namespace F1Portal.Api.Common.Integrations.F1Circuits;

public sealed record F1CircuitLocationDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("location")] string? Location,
    [property: JsonPropertyName("lat")] double Lat,
    [property: JsonPropertyName("lon")] double Lon);

public sealed record F1CircuitGeometryDto(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("coordinates")] List<List<double>> Coordinates);

public sealed record F1CircuitFeatureDto(
    [property: JsonPropertyName("geometry")] F1CircuitGeometryDto? Geometry);

public sealed record F1CircuitGeoJsonDto(
    [property: JsonPropertyName("features")] List<F1CircuitFeatureDto> Features);
