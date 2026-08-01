using System.Net.Http.Json;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Drivers;
using F1Portal.Api.Features.Drivers.Commands;
using F1Portal.Api.Features.Drivers.Domain;
using F1Portal.Api.Features.Drivers.Queries;
using F1Portal.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Features.Drivers;

public sealed class ImportDriverPhotosTests(ImportDriverPhotosApiFixture fixture) : IClassFixture<ImportDriverPhotosApiFixture>
{
    [Fact]
    public async Task ImportPhotos_MatchesByPermanentNumber_AndSkipsUnmatched()
    {
        using (var scope = fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Drivers.AddRange(
                new Driver
                {
                    JolpicaDriverId = "driver_one",
                    GivenName = "One",
                    FamilyName = "Matched",
                    PermanentNumber = 1,
                },
                new Driver
                {
                    JolpicaDriverId = "driver_forty_four",
                    GivenName = "FortyFour",
                    FamilyName = "Matched",
                    PermanentNumber = 44,
                },
                new Driver
                {
                    JolpicaDriverId = "driver_seven",
                    GivenName = "Seven",
                    FamilyName = "Unmatched",
                    PermanentNumber = 7,
                });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var client = fixture.CreateClient();

        var response = await client.PostAsync("/api/drivers/import-photos", null, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ImportDriverPhotos.Response>(TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(2, result.Matched);
        Assert.Equal(2, result.Updated);

        var one = await client.GetFromJsonAsync<GetDriverById.Response>("/api/drivers/driver_one", TestContext.Current.CancellationToken);
        var fortyFour = await client.GetFromJsonAsync<GetDriverById.Response>("/api/drivers/driver_forty_four", TestContext.Current.CancellationToken);
        var seven = await client.GetFromJsonAsync<GetDriverById.Response>("/api/drivers/driver_seven", TestContext.Current.CancellationToken);

        Assert.Equal("https://example.test/headshots/1.png", one?.PhotoUrl);
        Assert.Equal("https://example.test/headshots/44.png", fortyFour?.PhotoUrl);
        Assert.Null(seven?.PhotoUrl);
    }
}
