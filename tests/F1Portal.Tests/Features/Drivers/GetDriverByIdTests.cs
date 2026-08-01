using System.Net;
using System.Net.Http.Json;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Drivers;
using F1Portal.Api.Features.Drivers.Domain;
using F1Portal.Api.Features.Drivers.Queries;
using F1Portal.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Features.Drivers;

public sealed class GetDriverByIdTests(ApiFixture fixture) : IClassFixture<ApiFixture>, IAsyncLifetime
{
    public ValueTask InitializeAsync() => new(fixture.ResetDatabaseAsync());

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetDriverById_ReturnsDriver_WhenExists()
    {
        using (var scope = fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Drivers.Add(new Driver
            {
                JolpicaDriverId = "max_verstappen",
                GivenName = "Max",
                FamilyName = "Verstappen",
                Code = "VER",
                PermanentNumber = 3,
                Nationality = "Dutch",
                DateOfBirth = new DateOnly(1997, 9, 30),
                Url = "http://en.wikipedia.org/wiki/Max_Verstappen",
            });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var client = fixture.CreateClient();
        var response = await client.GetFromJsonAsync<GetDriverById.Response>(
            "/api/drivers/max_verstappen", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal("Max", response.GivenName);
        Assert.Equal("Verstappen", response.FamilyName);
        Assert.Equal("VER", response.Code);
        Assert.Equal(3, response.PermanentNumber);
        Assert.Equal("Dutch", response.Nationality);
        Assert.Equal(new DateOnly(1997, 9, 30), response.DateOfBirth);
    }

    [Fact]
    public async Task GetDriverById_ReturnsNotFound_WhenMissing()
    {
        var client = fixture.CreateClient();

        var response = await client.GetAsync("/api/drivers/does_not_exist", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
