using F1Portal.Api.Features.Constructors;
using F1Portal.Api.Features.Drivers;
using F1Portal.Api.Features.Drivers.Domain;

namespace F1Portal.Api.Features.Races.Domain;

/// <summary>
/// The winner of a completed race. References <see cref="Driver"/> across a feature
/// boundary by design — see spec FPL-002, "On the VSA boundary".
/// </summary>
public class RaceWinner
{
    public int RaceId { get; set; }
    public Race? Race { get; set; }

    public int DriverId { get; set; }
    public Driver? Driver { get; set; }

    public int ConstructorId { get; set; }
    public Constructor? Constructor { get; set; }

    public int? Grid { get; set; }
    public int? Laps { get; set; }
    public long? TimeMillis { get; set; }
    public string? Status { get; set; }
}
