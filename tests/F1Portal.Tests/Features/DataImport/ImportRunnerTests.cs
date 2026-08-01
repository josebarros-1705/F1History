using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.DataImport;
using F1Portal.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Features.DataImport;

public sealed class ImportRunnerTests(ImportApiFixture fixture) : IClassFixture<ImportApiFixture>, IAsyncLifetime
{
    public ValueTask InitializeAsync()
    {
        fixture.Jolpica.ThrowOnEveryRequest = false;
        fixture.F1Circuits.FailLocations = false;
        return new(fixture.ResetDatabaseAsync());
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<T> WithRunnerAsync<T>(Func<ImportRunner, Task<T>> action)
    {
        using var scope = fixture.Services.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<ImportRunner>();
        return await action(runner);
    }

    private async Task<TResult> QueryAsync<TResult>(Func<AppDbContext, Task<TResult>> query)
    {
        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await query(db);
    }

    [Fact]
    public async Task RunAsync_RecordsSuccessfulRun()
    {
        // AC-22: a completed import is recorded so the UI can report freshness.
        var succeeded = await WithRunnerAsync(runner =>
            runner.RunAsync(ImportType.History, TestContext.Current.CancellationToken));

        Assert.True(succeeded);

        var run = await QueryAsync(db => db.ImportRuns.SingleAsync(TestContext.Current.CancellationToken));

        Assert.True(run.Succeeded);
        Assert.NotNull(run.CompletedAtUtc);
        Assert.Null(run.Error);
        Assert.Equal(ImportType.History, run.ImportType);
    }

    [Fact]
    public async Task RunAsync_RecordsFailure_AndLeavesStoredDataUntouched()
    {
        // AC-23: a failed import must not advance freshness or damage existing data.
        await WithRunnerAsync(runner => runner.RunAsync(ImportType.History, TestContext.Current.CancellationToken));
        var racesBefore = await QueryAsync(db => db.Races.CountAsync(TestContext.Current.CancellationToken));

        fixture.Jolpica.ThrowOnEveryRequest = true;

        var succeeded = await WithRunnerAsync(runner =>
            runner.RunAsync(ImportType.CurrentSeason, TestContext.Current.CancellationToken));

        Assert.False(succeeded);

        var racesAfter = await QueryAsync(db => db.Races.CountAsync(TestContext.Current.CancellationToken));
        var failed = await QueryAsync(db => db.ImportRuns
            .SingleAsync(run => run.ImportType == ImportType.CurrentSeason, TestContext.Current.CancellationToken));

        Assert.Equal(racesBefore, racesAfter);
        Assert.False(failed.Succeeded);
        Assert.NotNull(failed.Error);
    }

    [Fact]
    public async Task GetLastSuccessAsync_IgnoresFailedRuns()
    {
        // AC-18: a broken import must not look like a healthy one.
        fixture.Jolpica.ThrowOnEveryRequest = true;
        await WithRunnerAsync(runner => runner.RunAsync(ImportType.History, TestContext.Current.CancellationToken));

        var lastSuccess = await WithRunnerAsync(runner =>
            runner.GetLastSuccessAsync(ImportType.History, TestContext.Current.CancellationToken));

        Assert.Null(lastSuccess);
    }

    [Fact]
    public async Task NeedsInitialHistoryImport_IsTrue_OnAFreshDatabase()
    {
        // AC-27: a fresh deploy must not serve an empty homepage until the first monthly tick.
        var needed = await WithRunnerAsync(runner =>
            runner.NeedsInitialHistoryImportAsync(TestContext.Current.CancellationToken));

        Assert.True(needed);
    }

    [Fact]
    public async Task NeedsInitialHistoryImport_IsFalse_AfterASuccessfulRun()
    {
        await WithRunnerAsync(runner => runner.RunAsync(ImportType.History, TestContext.Current.CancellationToken));

        var needed = await WithRunnerAsync(runner =>
            runner.NeedsInitialHistoryImportAsync(TestContext.Current.CancellationToken));

        Assert.False(needed);
    }

    [Fact]
    public async Task NeedsInitialHistoryImport_StaysTrue_WhenTheOnlyRunFailed()
    {
        fixture.Jolpica.ThrowOnEveryRequest = true;
        await WithRunnerAsync(runner => runner.RunAsync(ImportType.History, TestContext.Current.CancellationToken));

        var needed = await WithRunnerAsync(runner =>
            runner.NeedsInitialHistoryImportAsync(TestContext.Current.CancellationToken));

        Assert.True(needed);
    }

    [Fact]
    public async Task ImportFreshness_ReportsLastSuccessfulCompletion()
    {
        await WithRunnerAsync(runner => runner.RunAsync(ImportType.History, TestContext.Current.CancellationToken));

        using var scope = fixture.Services.CreateScope();
        var freshness = scope.ServiceProvider.GetRequiredService<ImportFreshness>();

        var asOf = await freshness.GetLastSuccessfulImportAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(asOf);
        Assert.Equal(fixture.Clock.Now, asOf);
    }
}
