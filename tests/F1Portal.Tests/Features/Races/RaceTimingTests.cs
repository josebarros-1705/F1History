using F1Portal.Api.Features.Races;
using F1Portal.Api.Features.Races.Domain;

namespace F1Portal.Tests.Features.Races;

/// <summary>
/// Covers the rule that decides when the homepage advances from one round to the next
/// (spec FPL-002, AC-9/AC-10). Pure logic, so these run without a database.
/// </summary>
public sealed class RaceTimingTests
{
    private static readonly DateTimeOffset RaceStart = new(2026, 8, 23, 13, 0, 0, TimeSpan.Zero);

    private static Race RaceWithStart(DateTimeOffset start) => new()
    {
        RaceName = "Dutch Grand Prix",
        Season = 2026,
        Round = 12,
        RaceDate = DateOnly.FromDateTime(start.UtcDateTime),
        RaceStartUtc = start,
    };

    [Fact]
    public void IsFinished_IsFalse_BeforeLightsOut()
    {
        Assert.False(RaceTiming.IsFinished(RaceWithStart(RaceStart), RaceStart.AddMinutes(-1)));
    }

    [Fact]
    public void IsFinished_IsFalse_WhileRaceIsRunning()
    {
        // AC-9: the in-progress race stays the centerpiece rather than advancing at lights out.
        Assert.False(RaceTiming.IsFinished(RaceWithStart(RaceStart), RaceStart.AddHours(1)));
    }

    [Fact]
    public void IsFinished_IsFalse_JustBeforeThreshold()
    {
        Assert.False(RaceTiming.IsFinished(RaceWithStart(RaceStart), RaceStart.AddHours(3).AddSeconds(-1)));
    }

    [Fact]
    public void IsFinished_IsTrue_AtThreshold()
    {
        Assert.True(RaceTiming.IsFinished(RaceWithStart(RaceStart), RaceStart + RaceTiming.FinishThreshold));
    }

    [Fact]
    public void IsFinished_IsTrue_LongAfterTheRace()
    {
        Assert.True(RaceTiming.IsFinished(RaceWithStart(RaceStart), RaceStart.AddDays(3)));
    }

    [Fact]
    public void IsFinished_UsesRaceDate_WhenNoStartTimePublished()
    {
        // Historical races carry a date but no time; the whole race day counts as in progress.
        var race = new Race
        {
            RaceName = "British Grand Prix",
            Season = 1950,
            Round = 1,
            RaceDate = new DateOnly(1950, 5, 13),
            RaceStartUtc = null,
        };

        var duringRaceDay = new DateTimeOffset(1950, 5, 13, 23, 0, 0, TimeSpan.Zero);
        var dayAfter = new DateTimeOffset(1950, 5, 14, 0, 0, 0, TimeSpan.Zero);

        Assert.False(RaceTiming.IsFinished(race, duringRaceDay));
        Assert.True(RaceTiming.IsFinished(race, dayAfter));
    }
}
