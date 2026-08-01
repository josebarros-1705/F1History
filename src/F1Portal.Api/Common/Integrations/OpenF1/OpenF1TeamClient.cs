using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace F1Portal.Api.Common.Integrations.OpenF1;

public sealed record OpenF1TeamDto(
    [property: JsonPropertyName("team_name")] string? TeamName,
    [property: JsonPropertyName("team_colour")] string? TeamColour);

/// <summary>
/// Reads team colours from OpenF1.
/// </summary>
/// <remarks>
/// Team logos are trademarks with no freely licensed source, so the constructor tables use
/// the official team colour instead — factual data that gives the same at-a-glance
/// identification without the licensing exposure.
/// </remarks>
public sealed class OpenF1TeamClient(HttpClient httpClient)
{
    /// <summary>
    /// Distinct team name to colour for the latest session. Colours are returned without a
    /// leading '#'.
    /// </summary>
    public async Task<IReadOnlyDictionary<string, string>> GetTeamColoursAsync(CancellationToken cancellationToken)
    {
        var entries = await httpClient.GetFromJsonAsync<List<OpenF1TeamDto>>(
            "drivers?session_key=latest", cancellationToken);

        var colours = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in entries ?? [])
        {
            if (!string.IsNullOrWhiteSpace(entry.TeamName) && !string.IsNullOrWhiteSpace(entry.TeamColour))
            {
                colours[entry.TeamName] = entry.TeamColour.TrimStart('#');
            }
        }

        return colours;
    }
}
