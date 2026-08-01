using F1Portal.Api.Features.Circuits;
using F1Portal.Api.Features.Circuits.Domain;

namespace F1Portal.Api.Features.Races.Domain;

public class Race
{
    public int Id { get; set; }
    public int Season { get; set; }
    public int Round { get; set; }
    public required string RaceName { get; set; }
    public string? Url { get; set; }

    public int CircuitId { get; set; }
    public Circuit? Circuit { get; set; }

    public DateOnly RaceDate { get; set; }

    /// <summary>
    /// Race start in UTC. Null for historical races where no start time was published;
    /// such races are considered finished once <see cref="RaceDate"/> is in the past.
    /// </summary>
    public DateTimeOffset? RaceStartUtc { get; set; }

    public DateTimeOffset? FirstPracticeUtc { get; set; }
    public DateTimeOffset? SecondPracticeUtc { get; set; }
    public DateTimeOffset? ThirdPracticeUtc { get; set; }
    public DateTimeOffset? QualifyingUtc { get; set; }
    public DateTimeOffset? SprintQualifyingUtc { get; set; }
    public DateTimeOffset? SprintUtc { get; set; }

    public RaceWinner? Winner { get; set; }
}
