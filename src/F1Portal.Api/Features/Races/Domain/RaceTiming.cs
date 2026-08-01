namespace F1Portal.Api.Features.Races.Domain;

public enum RaceState
{
    Completed,
    Next,
    Upcoming,
}

/// <summary>
/// Decides when a race counts as finished, which is what makes the homepage advance from
/// one round to the next.
/// </summary>
public static class RaceTiming
{
    /// <summary>
    /// How long after lights out a race is still considered in progress.
    /// </summary>
    /// <remarks>
    /// Spec FPL-002 keeps the in-progress weekend as the centerpiece through Sunday rather
    /// than advancing the moment the race starts. Three hours covers a full race distance
    /// including a red flag; it is recorded as a deferred decision and may need revisiting
    /// if a heavily delayed race is observed advancing early.
    /// </remarks>
    public static readonly TimeSpan FinishThreshold = TimeSpan.FromHours(3);

    public static bool IsFinished(Race race, DateTimeOffset now)
    {
        if (race.RaceStartUtc is { } start)
        {
            return now >= start + FinishThreshold;
        }

        // Historical races publish no start time; treat the whole race day as in progress.
        return race.RaceDate < DateOnly.FromDateTime(now.UtcDateTime);
    }
}
