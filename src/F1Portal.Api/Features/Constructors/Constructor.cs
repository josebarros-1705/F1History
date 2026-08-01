namespace F1Portal.Api.Features.Constructors;

public class Constructor
{
    public int Id { get; set; }
    public required string JolpicaConstructorId { get; set; }
    public required string Name { get; set; }
    public string? Nationality { get; set; }
    public string? Url { get; set; }

    /// <summary>
    /// Official team colour as a six-digit hex value without a leading '#', from OpenF1.
    /// Null for historical constructors, which OpenF1 does not cover.
    /// </summary>
    public string? Colour { get; set; }
}
