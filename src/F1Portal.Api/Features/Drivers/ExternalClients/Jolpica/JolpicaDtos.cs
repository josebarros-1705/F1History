using System.Text.Json.Serialization;
using F1Portal.Api.Features.Drivers.Domain;

namespace F1Portal.Api.Features.Drivers.ExternalClients.Jolpica;

public sealed record JolpicaDriversResponse(
    [property: JsonPropertyName("MRData")] JolpicaMrData MRData);

public sealed record JolpicaMrData(
    [property: JsonPropertyName("total")] string Total,
    [property: JsonPropertyName("DriverTable")] JolpicaDriverTable DriverTable);

public sealed record JolpicaDriverTable(
    [property: JsonPropertyName("Drivers")] List<JolpicaDriverDto> Drivers);

public sealed record JolpicaDriverDto(
    [property: JsonPropertyName("driverId")] string DriverId,
    [property: JsonPropertyName("permanentNumber")] string? PermanentNumber,
    [property: JsonPropertyName("code")] string? Code,
    [property: JsonPropertyName("url")] string? Url,
    [property: JsonPropertyName("givenName")] string GivenName,
    [property: JsonPropertyName("familyName")] string FamilyName,
    [property: JsonPropertyName("dateOfBirth")] string? DateOfBirth,
    [property: JsonPropertyName("nationality")] string? Nationality)
{
    public Driver ToEntity()
    {
        var entity = new Driver
        {
            JolpicaDriverId = DriverId,
            GivenName = GivenName,
            FamilyName = FamilyName,
            Nationality = Nationality,
        };
        ApplyTo(entity);
        return entity;
    }

    public void ApplyTo(Driver entity)
    {
        entity.PermanentNumber = int.TryParse(PermanentNumber, out var permanentNumber) ? permanentNumber : null;
        entity.Code = Code;
        entity.Url = Url;
        entity.GivenName = GivenName;
        entity.FamilyName = FamilyName;
        entity.DateOfBirth = DateOnly.TryParse(DateOfBirth, out var dateOfBirth) ? dateOfBirth : null;
        entity.Nationality = Nationality;
    }
}
