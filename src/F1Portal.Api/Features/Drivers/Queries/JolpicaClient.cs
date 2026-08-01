using F1Portal.Api.Features.Drivers.ExternalClients.Jolpica;

namespace F1Portal.Api.Features.Drivers.Queries;

public sealed class JolpicaClient(HttpClient httpClient)
{
    public async Task<JolpicaDriversResponse> GetDriversPageAsync(int offset, int limit, CancellationToken cancellationToken)
    {
        var response = await httpClient.GetFromJsonAsync<JolpicaDriversResponse>(
            $"drivers.json?limit={limit}&offset={offset}", cancellationToken);

        return response ?? throw new InvalidOperationException("Jolpica-F1 returned an empty drivers response.");
    }
}
