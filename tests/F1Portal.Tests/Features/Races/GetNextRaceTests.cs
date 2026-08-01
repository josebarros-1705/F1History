using System.Net;
using System.Net.Http.Json;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Races;
using F1Portal.Api.Features.Races.Domain;
using F1Portal.Api.Features.Races.Queries;
using F1Portal.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Features.Races;

public sealed class GetNextRaceTests(SeasonApiFixture fixture) : IClassFixture<SeasonApiFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Round1Start = new(2026, 3, 8, 4, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Round2Start = new(2026, 3, 15, 7, 0, 0, TimeSpan.Zero);

    public ValueTask InitializeAsync() => new(fixture.ResetAsync());

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task SeedTwoRoundSeasonAsync()
    {
        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var albert = SeasonSeed.Circuit("albert_park", "Albert Park", -37.8497, 144.968, "M0 0 L10 10 Z");
        var shanghai = SeasonSeed.Circuit("shanghai", "Shanghai International");
        var driver = SeasonSeed.Driver("verstappen", "Max", "Verstappen", "VER");
        var team = SeasonSeed.Constructor("red_bull", "Red Bull");

        var round1 = SeasonSeed.Race(2026, 1, albert, Round1Start, "Australian Grand Prix");
        var round2 = SeasonSeed.Race(2026, 2, shanghai, Round2Start, "Chinese Grand Prix");

        db.AddRange(albert, shanghai, driver, team, round1, round2);
        db.Add(SeasonSeed.Winner(round1, driver, team));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task GetNextRace_ReturnsFirstRound_BeforeTheSeasonStarts()
    {
        await SeedTwoRoundSeasonAsync();
        fixture.Clock.Now = Round1Start.AddDays(-2);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetNextRace.Response>("/api/races/next", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.False(response.IsFallback);
        Assert.Equal(1, response.Race.Round);
    }

    [Fact]
    public async Task GetNextRace_ReturnsCurrentWeekend_WhileRaceIsRunning()
    {
        // AC-9: the in-progress race stays the centerpiece rather than advancing at lights out.
        await SeedTwoRoundSeasonAsync();
        fixture.Clock.Now = Round1Start.AddHours(1);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetNextRace.Response>("/api/races/next", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.False(response.IsFallback);
        Assert.Equal(1, response.Race.Round);
    }

    [Fact]
    public async Task GetNextRace_AdvancesToNextRound_AfterFinishThreshold()
    {
        await SeedTwoRoundSeasonAsync();
        fixture.Clock.Now = Round1Start + RaceTiming.FinishThreshold;

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetNextRace.Response>("/api/races/next", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(2, response.Race.Round);
    }

    [Fact]
    public async Task GetNextRace_FallsBackToMostRecentRace_WhenSeasonIsOver()
    {
        // AC-10: the panel never goes dead once the last race has run.
        await SeedTwoRoundSeasonAsync();
        fixture.Clock.Now = Round2Start.AddDays(30);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetNextRace.Response>("/api/races/next", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.True(response.IsFallback);
        Assert.Equal(2, response.Race.Round);
    }

    [Fact]
    public async Task GetNextRace_IncludesWinner_WhenFallingBack()
    {
        using (var scope = fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var circuit = SeasonSeed.Circuit("albert_park", "Albert Park");
            var driver = SeasonSeed.Driver("verstappen", "Max", "Verstappen", "VER");
            var team = SeasonSeed.Constructor("red_bull", "Red Bull");
            var race = SeasonSeed.Race(2026, 1, circuit, Round1Start, "Australian Grand Prix");

            db.AddRange(circuit, driver, team, race);
            db.Add(SeasonSeed.Winner(race, driver, team));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        fixture.Clock.Now = Round1Start.AddDays(10);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetNextRace.Response>("/api/races/next", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.True(response.IsFallback);
        Assert.NotNull(response.Winner);
        Assert.Equal("Verstappen", response.Winner.FamilyName);
    }

    [Fact]
    public async Task GetNextRace_ListsOnlySessionsThatExist()
    {
        // AC-8: absent sessions are omitted, not rendered empty.
        await SeedTwoRoundSeasonAsync();
        fixture.Clock.Now = Round1Start.AddDays(-2);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetNextRace.Response>("/api/races/next", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.DoesNotContain(response.Race.Sessions, session => session.Name == "Sprint");
        Assert.Contains(response.Race.Sessions, session => session.Name == "Qualifying");
        Assert.Contains(response.Race.Sessions, session => session.Name == "Race");
    }

    [Fact]
    public async Task GetNextRace_ExposesTrackGeometry_WhenCircuitHasIt()
    {
        await SeedTwoRoundSeasonAsync();
        fixture.Clock.Now = Round1Start.AddDays(-2);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetNextRace.Response>("/api/races/next", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal("M0 0 L10 10 Z", response.Race.Circuit.TrackPath);
    }

    [Fact]
    public async Task GetNextRace_ReturnsNullTrackPath_WhenCircuitHasNoGeometry()
    {
        // AC-7: the client falls back to a coordinate locator rather than a broken shape.
        await SeedTwoRoundSeasonAsync();
        fixture.Clock.Now = Round1Start + RaceTiming.FinishThreshold;

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetNextRace.Response>("/api/races/next", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(2, response.Race.Round);
        Assert.Null(response.Race.Circuit.TrackPath);
    }

    [Fact]
    public async Task GetNextRace_Returns404_WhenNoRacesExist()
    {
        var response = await fixture.CreateClient()
            .GetAsync("/api/races/next", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
