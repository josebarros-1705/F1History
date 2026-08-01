using System.Globalization;
using System.Text.RegularExpressions;
using F1Portal.Api.Common.Integrations.F1Circuits;

namespace F1Portal.Tests.Features.Circuits;

/// <summary>
/// Covers the GeoJSON to SVG projection (spec FPL-002, AC-6/AC-21). Pure logic, so these
/// run without a database.
/// </summary>
public sealed class TrackPathBuilderTests
{
    [Fact]
    public void Build_ReturnsNull_WhenFewerThanTwoCoordinates()
    {
        Assert.Null(TrackPathBuilder.Build([]));
        Assert.Null(TrackPathBuilder.Build([[4.54, 52.38]]));
    }

    [Fact]
    public void Build_ReturnsNull_WhenAllCoordinatesAreIdentical()
    {
        var path = TrackPathBuilder.Build([[4.54, 52.38], [4.54, 52.38], [4.54, 52.38]]);

        Assert.Null(path);
    }

    [Fact]
    public void Build_ProducesClosedPathStartingWithMoveTo()
    {
        var path = TrackPathBuilder.Build([[0d, 0d], [0d, 1d], [1d, 1d], [1d, 0d]]);

        Assert.NotNull(path);
        Assert.StartsWith("M", path.Path, StringComparison.Ordinal);
        Assert.EndsWith("Z", path.Path, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_NormalizesLongestAxisToCanvasSize()
    {
        var path = TrackPathBuilder.Build([[0d, 0d], [0d, 1d], [0.2d, 0.5d]]);

        Assert.NotNull(path);

        var coordinates = ParseCoordinates(path.Path);
        var maxX = coordinates.Max(point => point.X);
        var maxY = coordinates.Max(point => point.Y);

        Assert.Equal(0d, coordinates.Min(point => point.X), 1);
        Assert.Equal(0d, coordinates.Min(point => point.Y), 1);
        Assert.Equal(1000d, Math.Max(maxX, maxY), 1);
    }

    [Fact]
    public void Build_ScalesLongitudeByLatitude_SoHighLatitudeTracksAreNotStretched()
    {
        // One degree of longitude covers roughly half the ground distance of one degree of
        // latitude at 60°N. A square in degrees must therefore render about twice as tall
        // as it is wide, not as a square.
        var path = TrackPathBuilder.Build([[0d, 60d], [1d, 60d], [1d, 61d], [0d, 61d]]);

        Assert.NotNull(path);

        var parts = path.ViewBox.Split(' ');
        var width = double.Parse(parts[2], CultureInfo.InvariantCulture);
        var height = double.Parse(parts[3], CultureInfo.InvariantCulture);

        Assert.Equal(2d, height / width, 1);
    }

    [Fact]
    public void Build_InvertsLatitude_SoNorthIsUpInSvgCoordinates()
    {
        // SVG's y axis grows downward, so the northernmost point must have the smallest y.
        var path = TrackPathBuilder.Build([[0d, 0d], [0d, 1d], [0.5d, 0.5d]]);

        Assert.NotNull(path);

        var coordinates = ParseCoordinates(path.Path);

        Assert.Equal(0d, coordinates[1].Y, 1);
        Assert.True(coordinates[0].Y > coordinates[1].Y);
    }

    [Fact]
    public void Build_EmitsInvariantDecimalSeparator()
    {
        var path = TrackPathBuilder.Build([[0d, 0d], [0.37d, 1.11d], [1d, 0.4d]]);

        Assert.NotNull(path);
        Assert.DoesNotContain(",", path.Path, StringComparison.Ordinal);
    }

    [Fact]
    public void DistanceKm_MatchesKnownSeparation()
    {
        // Zandvoort as reported by Jolpica versus the f1-circuits dataset: essentially the
        // same point, which is what makes proximity matching viable.
        var distance = TrackPathBuilder.DistanceKm(52.3888d, 4.54092d, 52.389d, 4.541d);

        Assert.True(distance < 1d, $"expected under 1 km, got {distance}");
    }

    [Fact]
    public void DistanceKm_IsSymmetric()
    {
        var forward = TrackPathBuilder.DistanceKm(52.39d, 4.54d, 43.73d, 7.42d);
        var backward = TrackPathBuilder.DistanceKm(43.73d, 7.42d, 52.39d, 4.54d);

        Assert.Equal(forward, backward, 6);
    }

    private static List<(double X, double Y)> ParseCoordinates(string path)
    {
        var matches = Regex.Matches(path, @"[ML](-?[\d.]+) (-?[\d.]+)");

        return matches
            .Select(match => (
                double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
                double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture)))
            .ToList();
    }
}
