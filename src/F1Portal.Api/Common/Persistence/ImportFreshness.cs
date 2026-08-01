using Microsoft.EntityFrameworkCore;

namespace F1Portal.Api.Common.Persistence;

/// <summary>
/// Reports when data was last successfully refreshed, so the UI can show "as of &lt;date&gt;"
/// rather than presenting stale data as current (spec FPL-002, AC-17/AC-18).
/// </summary>
/// <remarks>
/// Reads the last <em>successful</em> run deliberately: a failed attempt must not advance
/// the timestamp, otherwise a broken import would look like a healthy one.
/// </remarks>
public sealed class ImportFreshness(AppDbContext db)
{
    public async Task<DateTimeOffset?> GetLastSuccessfulImportAsync(CancellationToken cancellationToken) =>
        await db.ImportRuns
            .Where(run => run.Succeeded && run.CompletedAtUtc != null)
            .OrderByDescending(run => run.CompletedAtUtc)
            .Select(run => run.CompletedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<DateTimeOffset?> GetLastSuccessfulImportAsync(ImportType importType, CancellationToken cancellationToken) =>
        await db.ImportRuns
            .Where(run => run.ImportType == importType && run.Succeeded && run.CompletedAtUtc != null)
            .OrderByDescending(run => run.CompletedAtUtc)
            .Select(run => run.CompletedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
}
