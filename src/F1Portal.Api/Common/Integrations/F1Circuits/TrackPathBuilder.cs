using System.Globalization;
using System.Text;

namespace F1Portal.Api.Common.Integrations.F1Circuits;

public sealed record TrackPath(string Path, string ViewBox);

/// <summary>
/// Converts f1-circuits GeoJSON coordinates into normalized SVG path data.
/// </summary>
public static class TrackPathBuilder
{
    private const double CanvasSize = 1000d;
    private const double EarthRadiusKm = 6371d;

    /// <summary>
    /// Projects lon/lat pairs onto a plane and normalizes them into a fixed-size viewBox.
    /// </summary>
    /// <remarks>
    /// Uses an equirectangular projection with longitude scaled by cos(mean latitude).
    /// Without that scaling a circuit's east-west extent is exaggerated the further it sits
    /// from the equator, and the track renders visibly stretched. The aspect ratio of the
    /// projected shape is preserved when fitting to the canvas so tracks are never distorted.
    /// SVG's y axis grows downward, so latitude is negated.
    /// </remarks>
    public static TrackPath? Build(IReadOnlyList<IReadOnlyList<double>> coordinates)
    {
        if (coordinates is null || coordinates.Count < 2)
        {
            return null;
        }

        var points = new List<(double X, double Y)>(coordinates.Count);
        var meanLatitude = coordinates.Where(c => c.Count >= 2).Average(c => c[1]);
        var longitudeScale = Math.Cos(meanLatitude * Math.PI / 180d);

        foreach (var coordinate in coordinates)
        {
            if (coordinate.Count < 2)
            {
                continue;
            }

            points.Add((coordinate[0] * longitudeScale, -coordinate[1]));
        }

        if (points.Count < 2)
        {
            return null;
        }

        var minX = points.Min(p => p.X);
        var maxX = points.Max(p => p.X);
        var minY = points.Min(p => p.Y);
        var maxY = points.Max(p => p.Y);

        var width = maxX - minX;
        var height = maxY - minY;
        var extent = Math.Max(width, height);

        if (extent <= 0)
        {
            return null;
        }

        var scale = CanvasSize / extent;
        var viewWidth = Math.Round(width * scale, 2);
        var viewHeight = Math.Round(height * scale, 2);

        var builder = new StringBuilder();

        for (var index = 0; index < points.Count; index++)
        {
            var x = Math.Round((points[index].X - minX) * scale, 2);
            var y = Math.Round((points[index].Y - minY) * scale, 2);

            builder.Append(index == 0 ? 'M' : 'L');
            builder.Append(x.ToString(CultureInfo.InvariantCulture));
            builder.Append(' ');
            builder.Append(y.ToString(CultureInfo.InvariantCulture));
            builder.Append(index == points.Count - 1 ? string.Empty : " ");
        }

        // Circuits are closed loops; the source data does not always repeat the first point.
        builder.Append(" Z");

        var viewBox = string.Create(
            CultureInfo.InvariantCulture,
            $"0 0 {viewWidth} {viewHeight}");

        return new TrackPath(builder.ToString(), viewBox);
    }

    /// <summary>Great-circle distance in kilometres.</summary>
    public static double DistanceKm(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        var phi1 = latitude1 * Math.PI / 180d;
        var phi2 = latitude2 * Math.PI / 180d;
        var deltaPhi = (latitude2 - latitude1) * Math.PI / 180d;
        var deltaLambda = (longitude2 - longitude1) * Math.PI / 180d;

        var a = (Math.Sin(deltaPhi / 2) * Math.Sin(deltaPhi / 2))
            + (Math.Cos(phi1) * Math.Cos(phi2) * Math.Sin(deltaLambda / 2) * Math.Sin(deltaLambda / 2));

        return 2 * EarthRadiusKm * Math.Asin(Math.Sqrt(a));
    }
}
