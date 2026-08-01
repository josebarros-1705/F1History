using F1Portal.Api.Common.Persistence;

namespace F1Portal.Api.Features.DataImport;

public sealed class ImportSchedulerOptions
{
    public const string SectionName = "ImportScheduler";

    public bool Enabled { get; set; } = true;

    /// <summary>How often the current season is refreshed. Standings move every race weekend.</summary>
    public TimeSpan CurrentSeasonInterval { get; set; } = TimeSpan.FromDays(1);

    /// <summary>How often the full history is refreshed. It barely changes within a season.</summary>
    public TimeSpan HistoryInterval { get; set; } = TimeSpan.FromDays(30);
}

/// <summary>
/// Drives the split import cadence: history on startup when never imported, then monthly;
/// the current season daily (spec FPL-002).
/// </summary>
/// <remarks>
/// Ticks are sequential by construction — a single loop awaits each import — so a slow run
/// delays the next tick rather than overlapping with it.
/// </remarks>
public sealed class ImportScheduler(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    IConfiguration configuration,
    ILogger<ImportScheduler> logger) : BackgroundService
{
    private readonly ImportSchedulerOptions _options =
        configuration.GetSection(ImportSchedulerOptions.SectionName).Get<ImportSchedulerOptions>() ?? new ImportSchedulerOptions();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("Import scheduler is disabled");
            return;
        }

        await RunDueImportsAsync(isStartup: true, stoppingToken);

        using var timer = new PeriodicTimer(_options.CurrentSeasonInterval, timeProvider);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunDueImportsAsync(isStartup: false, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Import scheduler stopping");
        }
    }

    private async Task RunDueImportsAsync(bool isStartup, CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<ImportRunner>();

            if (await IsHistoryDueAsync(runner, isStartup, cancellationToken))
            {
                await runner.RunAsync(ImportType.History, cancellationToken);
            }

            await runner.RunAsync(ImportType.CurrentSeason, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            // Deliberate deviation from the project's "no bare catch" rule: an unhandled
            // exception in a BackgroundService stops the whole host, which would turn a
            // failed import into an API outage. The spec requires the opposite — keep
            // serving stored data and report staleness (AC-18, AC-23). Anything reaching
            // here (an unapplied migration, an unreachable database) must not take the
            // site down; the next tick retries.
            logger.LogError(exception, "Scheduled import tick failed; the API continues serving stored data");
        }
    }

    private async Task<bool> IsHistoryDueAsync(ImportRunner runner, bool isStartup, CancellationToken cancellationToken)
    {
        if (isStartup)
        {
            // A fresh database must not serve an empty homepage until the first monthly tick.
            return await runner.NeedsInitialHistoryImportAsync(cancellationToken);
        }

        var lastSuccess = await runner.GetLastSuccessAsync(ImportType.History, cancellationToken);

        return lastSuccess is null || timeProvider.GetUtcNow() - lastSuccess >= _options.HistoryInterval;
    }
}
