using System.Text.Json.Serialization;

namespace F1Portal.Api.Features.Drivers.ExternalClients.OpenF1;

public sealed record OpenF1DriverDto(
    [property: JsonPropertyName("driver_number")] int? DriverNumber,
    [property: JsonPropertyName("headshot_url")] string? HeadshotUrl)
{
    // OpenF1's headshot_url always points at a "1col" Cloudinary transform — a
    // 93x93 thumbnail scaled down from an 840x840 original. Stripping the
    // transform segment serves the actual full-resolution source image.
    private const string ThumbnailSuffix = ".transform/1col/image.png";

    public string? FullResolutionHeadshotUrl =>
        HeadshotUrl?.EndsWith(ThumbnailSuffix, StringComparison.Ordinal) == true
            ? HeadshotUrl[..^ThumbnailSuffix.Length]
            : HeadshotUrl;
}
