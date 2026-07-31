using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace F1Portal.Tests.Fixtures;

public sealed class FakeJolpicaHandler : HttpMessageHandler
{
    public const int FirstPageCount = 100;
    public const int SecondPageCount = 3;
    public const int TotalDriverCount = FirstPageCount + SecondPageCount;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var query = QueryHelpers.ParseQuery(request.RequestUri!.Query);
        var offset = int.Parse(query["offset"].ToString());

        var drivers = offset == 0
            ? Enumerable.Range(1, FirstPageCount).Select(BuildDriver).ToList()
            : Enumerable.Range(FirstPageCount + 1, SecondPageCount).Select(BuildDriver).ToList();

        var payload = new
        {
            MRData = new
            {
                total = TotalDriverCount.ToString(),
                DriverTable = new { Drivers = drivers },
            },
        };

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(payload),
        };
        return Task.FromResult(response);
    }

    private static object BuildDriver(int index)
    {
        var hasFullDetails = index % 10 != 0;

        return new
        {
            driverId = $"fake_driver_{index}",
            givenName = $"Given{index}",
            familyName = $"Family{index}",
            code = hasFullDetails ? $"F{index:D3}" : null,
            permanentNumber = hasFullDetails ? index.ToString() : null,
            nationality = hasFullDetails ? "Testlandia" : null,
        };
    }
}
