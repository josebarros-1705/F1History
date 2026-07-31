using System.Net;
using System.Net.Http.Json;

namespace F1Portal.Tests.Fixtures;

public sealed class FakeOpenF1Handler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var payload = new object[]
        {
            new { driver_number = 1, headshot_url = "https://example.test/headshots/1.png" },
            new { driver_number = 44, headshot_url = "https://example.test/headshots/44.png" },
            new { driver_number = 999, headshot_url = "https://example.test/headshots/999.png" },
            new { driver_number = (int?)null, headshot_url = "https://example.test/headshots/no-number.png" },
        };

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(payload),
        };
        return Task.FromResult(response);
    }
}
