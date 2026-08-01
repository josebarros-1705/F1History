using System.Net;
using System.Net.Http.Json;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Drivers;
using F1Portal.Api.Features.Drivers.Domain;
using F1Portal.Api.Features.Drivers.Queries;
using F1Portal.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Features.Drivers;

public sealed class GetDriversTests(ApiFixture fixture) : IClassFixture<ApiFixture>, IAsyncLifetime
{
    public ValueTask InitializeAsync() => new(fixture.ResetDatabaseAsync());

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetDrivers_ReturnsEmpty_WhenNoDriversSeeded()
    {
        var client = fixture.CreateClient();

        var response = await client.GetFromJsonAsync<GetDrivers.Response>("/api/drivers", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Empty(response.Items);
        Assert.Equal(0, response.TotalCount);
    }

    [Fact]
    public async Task GetDrivers_ReturnsSeededDrivers_OrderedByFamilyName()
    {
        using (var scope = fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Drivers.AddRange(
                new Driver
                {
                    JolpicaDriverId = "z_driver",
                    GivenName = "Zoe",
                    FamilyName = "Zephyr",
                    Nationality = "British",
                },
                new Driver
                {
                    JolpicaDriverId = "a_driver",
                    GivenName = "Alex",
                    FamilyName = "Adams",
                    Nationality = "American",
                });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var client = fixture.CreateClient();
        var response = await client.GetFromJsonAsync<GetDrivers.Response>("/api/drivers", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(2, response.TotalCount);
        Assert.Equal("a_driver", response.Items[0].DriverId);
        Assert.Equal("z_driver", response.Items[1].DriverId);
    }

    [Fact]
    public async Task GetDrivers_ReturnsBadRequest_WhenPageSizeTooLarge()
    {
        var client = fixture.CreateClient();

        var response = await client.GetAsync("/api/drivers?pageSize=999", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
