using F1Portal.Api.Common.Caching;
using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.DataImport.Commands;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace F1Portal.Api.Features.DataImport;

/// <summary>
/// Executes an import, records the attempt, and evicts the caches it invalidated.
/// </summary>
/// <remarks>
/// Separated from the scheduler so the behaviour that matters — recording success and
/// failure, leaving stored data untouched on failure, evicting caches — is testable
/// without waiting on timers.
/// </remarks>
public sealed class ImportRunner(
    AppDbContext db,
    IMediator mediator,
    HybridCache cache,
    TimeProvider timeProvider,
    ILogger<ImportRunner> logger)
{
    public async Task<bool> RunAsync(ImportType importType, CancellationToken cancellationToken)
    {
        var run = new ImportRun
        {
            ImportType = importType,
            StartedAtUtc = timeProvider.GetUtcNow(),
        };

        db.ImportRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            if (importType == ImportType.History)
            {
                await mediator.Send(new ImportHistory.Command(), cancellationToken);
            }
            else
            {
                await mediator.Send(new ImportCurrentSeason.Command(), cancellationToken);
            }

            run.Succeeded = true;
            run.CompletedAtUtc = timeProvider.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);

            foreach (var tag in CacheTags.All)
            {
                await cache.RemoveByTagAsync(tag, cancellationToken);
            }

            return true;
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException or TaskCanceledException)
        {
            logger.LogError(exception, "{ImportType} import failed", importType);

            run.Succeeded = false;
            run.CompletedAtUtc = timeProvider.GetUtcNow();
            run.Error = exception.Message.Length > 2000 ? exception.Message[..2000] : exception.Message;
            await db.SaveChangesAsync(CancellationToken.None);

            return false;
        }
    }

    /// <summary>
    /// True when no history import has ever succeeded — a fresh database that would
    /// otherwise serve an empty homepage until the first monthly tick (AC-27).
    /// </summary>
    public async Task<bool> NeedsInitialHistoryImportAsync(CancellationToken cancellationToken)
    {
        var hasSucceeded = await db.ImportRuns
            .Where(run => run.ImportType == ImportType.History && run.Succeeded)
            .AnyAsync(cancellationToken);

        return !hasSucceeded;
    }

    public Task<DateTimeOffset?> GetLastSuccessAsync(ImportType importType, CancellationToken cancellationToken) =>
        db.ImportRuns
            .Where(run => run.ImportType == importType && run.Succeeded)
            .OrderByDescending(run => run.CompletedAtUtc)
            .Select(run => run.CompletedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
}
