using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.DataImport;
using F1Portal.Api.Features.DataImport.Commands;
using F1Portal.Tests.Fixtures;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Features.DataImport;

public sealed class ImportTests(ImportApiFixture fixture) : IClassFixture<ImportApiFixture>, IAsyncLifetime
{
    public ValueTask InitializeAsync()
    {
        fixture.Jolpica.ThrowOnEveryRequest = false;
        fixture.F1Circuits.FailLocations = false;
        fixture.OpenF1.Fail = false;
        return new(fixture.ResetDatabaseAsync());
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<T> SendAsync<T>(IRequest<T> request)
    {
        using var scope = fixture.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        return await mediator.Send(request, TestContext.Current.CancellationToken);
    }

    private async Task<TResult> QueryAsync<TResult>(Func<AppDbContext, Task<TResult>> query)
    {
        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await query(db);
    }

    [Fact]
    public async Task ImportHistory_PersistsCircuitsRacesAndWinners()
    {
        var response = await SendAsync(new ImportHistory.Command());

        Assert.Equal(2, response.Circuits);
        Assert.Equal(2, response.Races);
        Assert.Equal(1, response.Winners);

        var raceCount = await QueryAsync(db => db.Races.CountAsync(TestContext.Current.CancellationToken));
        var winnerCount = await QueryAsync(db => db.RaceWinners.CountAsync(TestContext.Current.CancellationToken));

        Assert.Equal(2, raceCount);
        Assert.Equal(1, winnerCount);
    }

    [Fact]
    public async Task ImportHistory_IsIdempotent_AndInsertsNoDuplicates()
    {
        // AC-20: re-running upserts in place.
        await SendAsync(new ImportHistory.Command());
        await SendAsync(new ImportHistory.Command());

        var circuits = await QueryAsync(db => db.Circuits.CountAsync(TestContext.Current.CancellationToken));
        var races = await QueryAsync(db => db.Races.CountAsync(TestContext.Current.CancellationToken));
        var winners = await QueryAsync(db => db.RaceWinners.CountAsync(TestContext.Current.CancellationToken));
        var drivers = await QueryAsync(db => db.Drivers.CountAsync(TestContext.Current.CancellationToken));

        Assert.Equal(2, circuits);
        Assert.Equal(2, races);
        Assert.Equal(1, winners);
        Assert.Equal(1, drivers);
    }

    [Fact]
    public async Task ImportHistory_AttachesTrackGeometry_OnlyToMatchedCircuits()
    {
        // AC-21: matched circuits get an outline; unmatched ones stay null for the locator.
        var response = await SendAsync(new ImportHistory.Command());

        Assert.Equal(1, response.CircuitsWithGeometry);

        var matched = await QueryAsync(db => db.Circuits
            .FirstAsync(circuit => circuit.JolpicaCircuitId == "zandvoort", TestContext.Current.CancellationToken));
        var unmatched = await QueryAsync(db => db.Circuits
            .FirstAsync(circuit => circuit.JolpicaCircuitId == "nowhere", TestContext.Current.CancellationToken));

        Assert.NotNull(matched.TrackPath);
        Assert.NotNull(matched.TrackViewBox);
        Assert.StartsWith("M", matched.TrackPath);
        Assert.Null(unmatched.TrackPath);
    }

    [Fact]
    public async Task ImportHistory_CreatesDriversFromResults_WhenDriversWereNeverImported()
    {
        // Race winners reference drivers; the import must not depend on the drivers slice
        // having run first.
        await SendAsync(new ImportHistory.Command());

        var driver = await QueryAsync(db => db.Drivers
            .FirstOrDefaultAsync(d => d.JolpicaDriverId == "antonelli", TestContext.Current.CancellationToken));

        Assert.NotNull(driver);
        Assert.Equal("Antonelli", driver.FamilyName);
        Assert.Equal(12, driver.PermanentNumber);
    }

    [Fact]
    public async Task ImportHistory_StillImportsCircuits_WhenTrackDatasetIsUnreachable()
    {
        // Track outlines are decorative; losing them must not fail the import.
        fixture.F1Circuits.FailLocations = true;

        var response = await SendAsync(new ImportHistory.Command());

        Assert.Equal(2, response.Circuits);
        Assert.Equal(0, response.CircuitsWithGeometry);
    }

    [Fact]
    public async Task ImportHistory_ParsesSessionTimesAndNullStartTimes()
    {
        await SendAsync(new ImportHistory.Command());

        var round1 = await QueryAsync(db => db.Races.FirstAsync(r => r.Round == 1, TestContext.Current.CancellationToken));
        var round2 = await QueryAsync(db => db.Races.FirstAsync(r => r.Round == 2, TestContext.Current.CancellationToken));

        Assert.Equal(new DateTimeOffset(2026, 8, 23, 13, 0, 0, TimeSpan.Zero), round1.RaceStartUtc);
        Assert.NotNull(round1.SprintUtc);
        Assert.NotNull(round1.QualifyingUtc);
        Assert.Null(round2.RaceStartUtc);
        Assert.Equal(new DateOnly(2026, 9, 6), round2.RaceDate);
    }

    [Fact]
    public async Task ImportCurrentSeason_PersistsBothStandingsTables()
    {
        await SendAsync(new ImportHistory.Command());

        var response = await SendAsync(new ImportCurrentSeason.Command());

        Assert.Equal(2, response.DriverStandings);
        Assert.Equal(1, response.ConstructorStandings);

        var leader = await QueryAsync(db => db.DriverStandings
            .OrderBy(standing => standing.Position)
            .FirstAsync(TestContext.Current.CancellationToken));

        Assert.Equal(219m, leader.Points);
        Assert.Equal(6, leader.Wins);
        Assert.Equal(11, leader.Round);
    }

    [Fact]
    public async Task ImportCurrentSeason_PreservesFractionalPoints()
    {
        await SendAsync(new ImportHistory.Command());
        await SendAsync(new ImportCurrentSeason.Command());

        var second = await QueryAsync(db => db.DriverStandings
            .FirstAsync(standing => standing.Position == 2, TestContext.Current.CancellationToken));

        Assert.Equal(169.5m, second.Points);
    }

    [Fact]
    public async Task ImportCurrentSeason_AppliesTeamColours_ToMatchedConstructorsOnly()
    {
        await SendAsync(new ImportHistory.Command());

        var response = await SendAsync(new ImportCurrentSeason.Command());

        // Mercedes matches; "Brand New Racing" and the null team name do not.
        Assert.Equal(1, response.TeamColours);

        var mercedes = await QueryAsync(db => db.Constructors
            .FirstAsync(c => c.JolpicaConstructorId == "mercedes", TestContext.Current.CancellationToken));

        Assert.Equal(FakeOpenF1TeamHandler.MercedesColour, mercedes.Colour);
    }

    [Fact]
    public async Task ImportCurrentSeason_StillRefreshesStandings_WhenTeamColoursAreUnavailable()
    {
        // Colours are presentation-only: losing them must not leave the standings stale.
        await SendAsync(new ImportHistory.Command());
        fixture.OpenF1.Fail = true;

        var response = await SendAsync(new ImportCurrentSeason.Command());

        Assert.Equal(0, response.TeamColours);
        Assert.Equal(2, response.DriverStandings);
    }

    [Fact]
    public async Task ImportCurrentSeason_ReplacesStandings_RatherThanAccumulating()
    {
        await SendAsync(new ImportHistory.Command());
        await SendAsync(new ImportCurrentSeason.Command());
        await SendAsync(new ImportCurrentSeason.Command());

        var count = await QueryAsync(db => db.DriverStandings.CountAsync(TestContext.Current.CancellationToken));

        Assert.Equal(2, count);
    }
}
