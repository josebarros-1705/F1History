using System.Net.Http.Json;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Races;
using F1Portal.Api.Features.Races.Queries;
using F1Portal.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Features.Races;

public sealed class GetSeasonCalendarTests(SeasonApiFixture fixture) : IClassFixture<SeasonApiFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset SeasonStart = new(2026, 3, 8, 4, 0, 0, TimeSpan.Zero);

    public ValueTask InitializeAsync() => new(fixture.ResetAsync());

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task SeedThreeRoundSeasonAsync()
    {
        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var circuit = SeasonSeed.Circuit("albert_park", "Albert Park", trackPath: "M0 0 L10 10");
        var driver = SeasonSeed.Driver("norris", "Lando", "Norris", "NOR");
        var team = SeasonSeed.Constructor("mclaren", "McLaren");

        var round1 = SeasonSeed.Race(2026, 1, circuit, SeasonStart);
        var round2 = SeasonSeed.Race(2026, 2, circuit, SeasonStart.AddDays(7), isSprint: true);
        var round3 = SeasonSeed.Race(2026, 3, circuit, SeasonStart.AddDays(14));

        db.AddRange(circuit, driver, team, round1, round2, round3);
        db.Add(SeasonSeed.Winner(round1, driver, team));
        db.Add(SeasonSeed.SuccessfulRun(ImportType.CurrentSeason, SeasonStart.AddDays(1)));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task GetSeasonCalendar_ReturnsEveryRound_InRoundOrder()
    {
        await SeedThreeRoundSeasonAsync();
        fixture.Clock.Now = SeasonStart.AddDays(-1);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetSeasonCalendar.Response>("/api/races", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal(2026, response.Season);
        Assert.Equal([1, 2, 3], response.Races.Select(race => race.Round));
    }

    [Fact]
    public async Task GetSeasonCalendar_MarksCompletedNextAndUpcomingStates()
    {
        // AC-2: exactly one round is "next", everything before it completed, the rest upcoming.
        await SeedThreeRoundSeasonAsync();
        fixture.Clock.Now = SeasonStart.AddDays(3);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetSeasonCalendar.Response>("/api/races", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal("completed", response.Races[0].State);
        Assert.Equal("next", response.Races[1].State);
        Assert.Equal("upcoming", response.Races[2].State);
        Assert.Single(response.Races, race => race.State == "next");
    }

    [Fact]
    public async Task GetSeasonCalendar_IncludesWinner_OnCompletedRounds()
    {
        await SeedThreeRoundSeasonAsync();
        fixture.Clock.Now = SeasonStart.AddDays(3);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetSeasonCalendar.Response>("/api/races", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal("Norris", response.Races[0].WinnerFamilyName);
        Assert.Null(response.Races[1].WinnerFamilyName);
    }

    [Fact]
    public async Task GetSeasonCalendar_IncludesTrackOutlineAndSprintFlag()
    {
        await SeedThreeRoundSeasonAsync();
        fixture.Clock.Now = SeasonStart.AddDays(-1);

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetSeasonCalendar.Response>("/api/races", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Equal("M0 0 L10 10", response.Races[0].TrackPath);
        Assert.Equal("0 0 1000 500", response.Races[0].TrackViewBox);
        Assert.False(response.Races[0].IsSprintWeekend);
        Assert.True(response.Races[1].IsSprintWeekend);
    }

    [Fact]
    public async Task GetSeasonCalendar_ReportsLastSuccessfulImport()
    {
        // AC-17: the freshness indicator comes from a successful run, not an attempt.
        await SeedThreeRoundSeasonAsync();

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetSeasonCalendar.Response>("/api/races", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.NotNull(response.AsOf);
    }

    [Fact]
    public async Task GetSeasonCalendar_ReturnsEmpty_ForSeasonWithNoRaces()
    {
        await SeedThreeRoundSeasonAsync();

        var response = await fixture.CreateClient()
            .GetFromJsonAsync<GetSeasonCalendar.Response>("/api/races?season=1999", TestContext.Current.CancellationToken);

        Assert.NotNull(response);
        Assert.Empty(response.Races);
    }
}
