namespace ApplePictureTools.Core.Models;

public sealed class PhotoMetadata
{
    public DateTimeOffset? TakenAt { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
}