using System.Net.Http.Json;
using F1Portal.Api.Features.Drivers;
using F1Portal.Api.Features.Drivers.Commands;
using F1Portal.Api.Features.Drivers.Queries;
using F1Portal.Tests.Fixtures;

namespace F1Portal.Tests.Features.Drivers;

public sealed class ImportDriversTests(ImportDriversApiFixture fixture) : IClassFixture<ImportDriversApiFixture>
{
    [Fact]
    public async Task Import_InsertsOnFirstRun_ThenUpdatesOnRerun()
    {
        var client = fixture.CreateClient();

        var firstResponse = await client.PostAsync("/api/drivers/import", null, TestContext.Current.CancellationToken);
        firstResponse.EnsureSuccessStatusCode();
        var first = await firstResponse.Content.ReadFromJsonAsync<ImportDrivers.Response>(TestContext.Current.CancellationToken);

        Assert.NotNull(first);
        Assert.Equal(FakeJolpicaHandler.TotalDriverCount, first.TotalFetched);
        Assert.Equal(FakeJolpicaHandler.TotalDriverCount, first.Inserted);
        Assert.Equal(0, first.Updated);

        var secondResponse = await client.PostAsync("/api/drivers/import", null, TestContext.Current.CancellationToken);
        secondResponse.EnsureSuccessStatusCode();
        var second = await secondResponse.Content.ReadFromJsonAsync<ImportDrivers.Response>(TestContext.Current.CancellationToken);

        Assert.NotNull(second);
        Assert.Equal(FakeJolpicaHandler.TotalDriverCount, second.TotalFetched);
        Assert.Equal(0, second.Inserted);
        Assert.Equal(FakeJolpicaHandler.TotalDriverCount, second.Updated);

        var list = await client.GetFromJsonAsync<GetDrivers.Response>("/api/drivers?pageSize=100", TestContext.Current.CancellationToken);

        Assert.NotNull(list);
        Assert.Equal(FakeJolpicaHandler.TotalDriverCount, list.TotalCount);
    }
}
