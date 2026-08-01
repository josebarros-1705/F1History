using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.DataImport;
using F1Portal.Api.Features.DataImport.Commands;
using F1Portal.Tests.Fixtures;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Features.DataImport;

/// <summary>
/// Regression cover for a pagination bug found by running a real import: the winners loop
/// ended when a page returned fewer races than the page size. Because that endpoint pages
/// over result rows and a 1950s shared drive credits two drivers with one win, a full page
/// of 100 results collapsed into 97 races and the import silently stopped after page one —
/// 97 winners instead of 1163.
/// </summary>
public sealed class ImportPaginationTests(ImportApiFixture fixture) : IClassFixture<ImportApiFixture>, IAsyncLifetime
{
    public ValueTask InitializeAsync()
    {
        fixture.Jolpica.ThrowOnEveryRequest = false;
        fixture.F1Circuits.FailLocations = false;
        fixture.Jolpica.LargeWinnerDataset = true;
        return new(fixture.ResetDatabaseAsync());
    }

    public ValueTask DisposeAsync()
    {
        fixture.Jolpica.LargeWinnerDataset = false;
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task ImportHistory_ContinuesPastFirstPage_WhenPageReturnsFewerRacesThanResults()
    {
        using var scope = fixture.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var response = await mediator.Send(new ImportHistory.Command(), TestContext.Current.CancellationToken);

        // Every race in the dataset must end up with a winner, not just the first page.
        Assert.Equal(FakeJolpicaApiHandler.LargeTotalResults, response.Races);
        Assert.True(
            response.Winners > FakeJolpicaApiHandler.LargeFirstPageRaces,
            $"import stopped after the first page: {response.Winners} winners");

        var winnerCount = await db.RaceWinners.CountAsync(TestContext.Current.CancellationToken);
        Assert.Equal(FakeJolpicaApiHandler.LargeTotalResults, winnerCount);
    }
}
