using Microsoft.EntityFrameworkCore;

namespace F1Portal.Api.Common.Persistence;

/// <summary>
/// Resolves "the current season" as the highest season stored, not the calendar year.
/// </summary>
/// <remarks>
/// Spec FPL-002: in January, before a new calendar is published, the calendar year names a
/// season with no data. The stored maximum always names a season that exists, and it makes
/// the previous-season standings fallback fall out naturally.
/// </remarks>
public sealed class SeasonResolver(AppDbContext db, TimeProvider timeProvider)
{
    public async Task<int> GetCurrentSeasonAsync(CancellationToken cancellationToken)
    {
        var stored = await db.Races.Select(race => (int?)race.Season).MaxAsync(cancellationToken);

        return stored ?? timeProvider.GetUtcNow().Year;
    }
}
