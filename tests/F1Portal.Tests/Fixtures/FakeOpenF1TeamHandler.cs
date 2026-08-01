using System.Net;
using System.Net.Http.Json;

namespace F1Portal.Tests.Fixtures;

/// <summary>
/// Stands in for OpenF1's team colours. Includes a team whose OpenF1 name differs from the
/// Jolpica name, and one Jolpica has never heard of.
/// </summary>
public sealed class FakeOpenF1TeamHandler : HttpMessageHandler
{
    public const string MercedesColour = "00D7B6";

    public bool Fail { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Fail)
        {
            throw new HttpRequestException("OpenF1 is unreachable");
        }

        var payload = new object[]
        {
            new { team_name = "Mercedes", team_colour = MercedesColour },
            // Two drivers share a team: the client must collapse duplicates.
            new { team_name = "Mercedes", team_colour = MercedesColour },
            new { team_name = "Brand New Racing", team_colour = "ABCDEF" },
            new { team_name = (string?)null, team_colour = "123456" },
        };

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(payload),
        });
    }
}
