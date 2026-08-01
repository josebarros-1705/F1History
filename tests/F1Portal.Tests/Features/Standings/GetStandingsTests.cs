using System.Net.Http.Json;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Standings;
using F1Portal.Api.Features.Standings.Queries;
using F1Portal.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Features.Standings;

public sealed class GetStandingsTests(SeasonApiFixture fixture) : IClassFixture<SeasonApiFixture>, IAsyncLifetime
{
    public ValueTask InitializeAsync() => new(fixture.ResetAsync());

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>Seeds races for <paramref name="raceSeason"/> and standings for <paramref name="standingsSeason"/>.</summary>
    private async Task SeedAsync(int raceSeason, int standingsSeason)
    {
        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var circuit = SeasonSeed.Circuit("albert_park", "Albert Park");
        var mercedes = SeasonSeed.Constructor("mercedes", "Mercedes");
        var ferrari = SeasonSeed.Constructor("ferrari", "Ferrari");
        var antonelli = SeasonSeed.Driver("antonelli", "Andrea Kimi", "Antonelli", "ANT");
        var hamilton = SeasonSeed.Driver("hamilton", "Lewis", "Hamilton", "HAM");

        db.AddRange(
            circuit,
            mercedes,
            ferrari,
            antonelli,
            hamilton,
            SeasonSeed.Race(raceSeason, 1, circuit, new DateTimeOffset(raceSeason, 3, 8, 4, 0, 0, TimeSpan.Zero)),
            SeasonSeed.DriverStanding(standingsSeason, 11, 1, antonelli, mercedes, 219m, 6),
            SeasonSeed.DriverStanding(standingsSeason, 11, 2, hamilton, ferrari, 169m, 1),
            SeasonSeed.ConstructorStanding(standingsSeason, 11, 1, mercedes, 400m, 7),
            SeasonSeed.ConstructorStanding(standingsSeason, 11, 2, ferrari, 300m, 3));

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task GetDriverStandings_ReturnsFullTable_OrderedByPosition()
    {
        // AC-14: every driver, not a truncated top five.
        await SeedAsync(2026, 2026);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetDriverStandings.Response>(
                "/api/standings/drivers", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(2026, response.Season);
        Assert.False(response.IsPreviousSeason);
        Assert.Equal([1, 2], response.Standings.Select(row => row.Position));
        Assert.Equal("ANT", response.Standings[0].Code);
        Assert.Equal(219m, response.Standings[0].Points);
        Assert.Equal(6, response.Standings[0].Wins);
        Assert.Equal("Mercedes", response.Standings[0].ConstructorName);
    }

    [Fact]
    public async Task GetConstructorStandings_ReturnsFullTable_OrderedByPosition()
    {
        // AC-15: the Constructors tab is backed by its own complete table.
        await SeedAsync(2026, 2026);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetConstructorStandings.Response>(
                "/api/standings/constructors", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal([1, 2], response.Standings.Select(row => row.Position));
        Assert.Equal("Mercedes", response.Standings[0].Name);
        Assert.Equal(400m, response.Standings[0].Points);
    }

    [Fact]
    public async Task GetDriverStandings_FallsBackToPreviousSeason_WhenNewSeasonHasNoStandings()
    {
        // AC-16: races exist for 2027 but no standings yet, so 2026's final table is shown.
        await SeedAsync(raceSeason: 2027, standingsSeason: 2026);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetDriverStandings.Response>(
                "/api/standings/drivers", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.True(response.IsPreviousSeason);
        Assert.Equal(2026, response.Season);
        Assert.Equal(2, response.Standings.Count);
    }

    [Fact]
    public async Task GetConstructorStandings_FallsBackToPreviousSeason_WhenNewSeasonHasNoStandings()
    {
        await SeedAsync(raceSeason: 2027, standingsSeason: 2026);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetConstructorStandings.Response>(
                "/api/standings/constructors", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.True(response.IsPreviousSeason);
        Assert.Equal(2026, response.Season);
    }

    [Fact]
    public async Task GetDriverStandings_ReturnsEmpty_WhenNothingIsStored()
    {
        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetDriverStandings.Response>(
                "/api/standings/drivers", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Empty(response.Standings);
    }
}
