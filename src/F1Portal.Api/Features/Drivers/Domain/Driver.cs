namespace F1Portal.Api.Features.Drivers.Domain;

public class Driver
{
    public int Id { get; set; }
    public required string JolpicaDriverId { get; set; }
    public int? PermanentNumber { get; set; }
    public string? Code { get; set; }
    public string? Url { get; set; }
    public string? PhotoUrl { get; set; }
    public required string GivenName { get; set; }
    public required string FamilyName { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Nationality { get; set; }
}
