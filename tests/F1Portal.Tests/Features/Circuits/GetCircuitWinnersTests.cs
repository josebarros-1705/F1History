using System.Net;
using System.Net.Http.Json;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Circuits;
using F1Portal.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Features.Circuits;

public sealed class GetCircuitWinnersTests(SeasonApiFixture fixture) : IClassFixture<SeasonApiFixture>, IAsyncLifetime
{
    public ValueTask InitializeAsync() => new(fixture.ResetAsync());

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task SeedWinnersAsync(int count)
    {
        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var circuit = SeasonSeed.Circuit("monaco", "Circuit de Monaco");
        var team = SeasonSeed.Constructor("ferrari", "Ferrari");
        db.AddRange(circuit, team);

        for (var index = 0; index < count; index++)
        {
            var season = 2000 + index;
            var driver = SeasonSeed.Driver($"driver_{season}", "Given", $"Family{season}");
            var race = SeasonSeed.Race(season, 1, circuit, new DateTimeOffset(season, 5, 25, 13, 0, 0, TimeSpan.Zero));

            db.AddRange(driver, race);
            db.Add(SeasonSeed.Winner(race, driver, team));
        }

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task GetCircuitWinners_ReturnsFiveMostRecent_NewestFirst()
    {
        // AC-11: newest-first, unlike Jolpica's oldest-first ordering.
        await SeedWinnersAsync(8);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetCircuitWinners.Response>(
                "/api/circuits/monaco/winners", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(5, response.Winners.Count);
        Assert.Equal([2007, 2006, 2005, 2004, 2003], response.Winners.Select(winner => winner.Season));
        Assert.Equal(8, response.TotalRaces);
    }

    [Fact]
    public async Task GetCircuitWinners_ReturnsWhatExists_WhenFewerThanRequested()
    {
        // AC-12: two winners means two rows, never padded.
        await SeedWinnersAsync(2);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetCircuitWinners.Response>(
                "/api/circuits/monaco/winners", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(2, response.Winners.Count);
    }

    [Fact]
    public async Task GetCircuitWinners_ReturnsEmpty_ForCircuitThatHasNeverHostedARace()
    {
        // AC-13: the client renders a "first race at this circuit" state from this.
        using (var scope = fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Add(SeasonSeed.Circuit("madring", "Circuito de Madring"));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetCircuitWinners.Response>(
                "/api/circuits/madring/winners", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Empty(response.Winners);
        Assert.Equal(0, response.TotalRaces);
    }

    [Fact]
    public async Task GetCircuitWinners_HonoursTakeParameter()
    {
        await SeedWinnersAsync(8);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetCircuitWinners.Response>(
                "/api/circuits/monaco/winners?take=3", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(3, response.Winners.Count);
    }

    [Fact]
    public async Task GetCircuitWinners_Returns404_ForUnknownCircuit()
    {
        var response = await fixture.CreateClient()
            .GetAsync("/api/circuits/not_a_circuit/winners", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetCircuitWinners_RejectsTakeAboveMaximum()
    {
        await SeedWinnersAsync(2);

        var response = await fixture.CreateClient()
            .GetAsync($"/api/circuits/monaco/winners?take={GetCircuitWinners.MaxTake + 1}",
                TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
