namespace F1Portal.Api.Features.Circuits.Domain;

public class Circuit
{
    public int Id { get; set; }
    public required string JolpicaCircuitId { get; set; }
    public required string Name { get; set; }
    public string? Locality { get; set; }
    public string? Country { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? Url { get; set; }

    /// <summary>
    /// Normalized SVG path data for the track outline, derived from the f1-circuits
    /// GeoJSON dataset. Null when the circuit has no match in that dataset.
    /// </summary>
    public string? TrackPath { get; set; }

    public string? TrackViewBox { get; set; }
}
