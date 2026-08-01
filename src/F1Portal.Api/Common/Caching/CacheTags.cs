namespace F1Portal.Api.Common.Caching;

/// <summary>
/// HybridCache tags for the homepage resources, so a completed import can evict exactly
/// what it invalidated rather than waiting for TTLs to lapse (spec FPL-002, AC-22).
/// </summary>
public static class CacheTags
{
    public const string Calendar = "calendar";
    public const string NextRace = "next-race";
    public const string Standings = "standings";
    public const string CircuitWinners = "circuit-winners";

    public static readonly string[] All = [Calendar, NextRace, Standings, CircuitWinners];

    public static TimeSpan CalendarExpiration => TimeSpan.FromHours(6);
    public static TimeSpan NextRaceExpiration => TimeSpan.FromMinutes(15);
    public static TimeSpan StandingsExpiration => TimeSpan.FromMinutes(15);
    public static TimeSpan CircuitWinnersExpiration => TimeSpan.FromHours(24);
}
