using F1Portal.Api.Features.Constructors;

namespace F1Portal.Api.Features.Standings.Domain;

public class ConstructorStanding
{
    public int Id { get; set; }
    public int Season { get; set; }
    public int Round { get; set; }
    public int Position { get; set; }
    public decimal Points { get; set; }
    public int Wins { get; set; }

    public int ConstructorId { get; set; }
    public Constructor? Constructor { get; set; }
}
