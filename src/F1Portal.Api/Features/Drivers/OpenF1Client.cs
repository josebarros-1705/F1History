using System.Net.Http.Json;

namespace F1Portal.Api.Features.Drivers;

public sealed class OpenF1Client(HttpClient httpClient)
{
    public async Task<List<OpenF1DriverDto>> GetLatestSessionDriversAsync(CancellationToken cancellationToken)
    {
        var response = await httpClient.GetFromJsonAsync<List<OpenF1DriverDto>>(
            "drivers?session_key=latest", cancellationToken);

        return response ?? [];
    }
}
