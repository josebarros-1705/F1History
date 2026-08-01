using System.Net;
using System.Net.Http.Json;

namespace F1Portal.Tests.Fixtures;

/// <summary>
/// Stands in for the bacinger/f1-circuits dataset. Serves one location that matches the
/// fake Zandvoort coordinates and none near the deliberately unmatched circuit.
/// </summary>
public sealed class FakeF1CircuitsHandler : HttpMessageHandler
{
    public bool FailLocations { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;

        if (path.EndsWith("f1-locations.json", StringComparison.Ordinal))
        {
            if (FailLocations)
            {
                throw new HttpRequestException("f1-circuits is unreachable");
            }

            var locations = new object[]
            {
                new { id = "nl-1948", name = "Circuit Zandvoort", location = "Zandvoort", lat = 52.389, lon = 4.541 },
            };

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(locations) });
        }

        if (path.EndsWith("nl-1948.geojson", StringComparison.Ordinal))
        {
            var geoJson = new
            {
                features = new object[]
                {
                    new
                    {
                        geometry = new
                        {
                            type = "LineString",
                            coordinates = new[]
                            {
                                new[] { 4.5405, 52.3884 },
                                new[] { 4.5421, 52.3908 },
                                new[] { 4.5427, 52.3916 },
                                new[] { 4.5450, 52.3890 },
                            },
                        },
                    },
                },
            };

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(geoJson) });
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
