using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;
using ImageMagick;

namespace ApplePictureTools.Infrastructure.Imaging;

public sealed class PhotoMetadataReader : IPhotoMetadataReader
{
    public Task<PhotoMetadata> ReadAsync(string imagePath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            using var image = new MagickImage(imagePath);
            var profile = image.GetExifProfile();
            if (profile is null)
            {
                return Task.FromResult(new PhotoMetadata());
            }

            var takenAt = TryReadTakenAt(profile);
            var latitude = TryReadGpsCoordinate(profile, ExifTag.GPSLatitude, ExifTag.GPSLatitudeRef);
            var longitude = TryReadGpsCoordinate(profile, ExifTag.GPSLongitude, ExifTag.GPSLongitudeRef);

            return Task.FromResult(new PhotoMetadata
            {
                TakenAt = takenAt,
                Latitude = latitude,
                Longitude = longitude
            });
        }
        catch (MagickException)
        {
            return Task.FromResult(new PhotoMetadata());
        }
    }

    private static DateTimeOffset? TryReadTakenAt(IExifProfile profile)
    {
        var value = profile.GetValue(ExifTag.DateTimeOriginal)?.Value?.ToString()
            ?? profile.GetValue(ExifTag.DateTime)?.Value?.ToString();
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return DateTime.TryParseExact(
            value,
            "yyyy:MM:dd HH:mm:ss",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeLocal,
            out var dateTime)
            ? new DateTimeOffset(dateTime)
            : null;
    }

    private static double? TryReadGpsCoordinate<TValue>(IExifProfile profile, ExifTag<TValue> coordinateTag, ExifTag<string> referenceTag)
        where TValue : notnull
    {
        var exifValue = profile.GetValue(coordinateTag);
        if (exifValue is null)
        {
            return null;
        }

        var coordinateValue = exifValue.Value;
        var coordinateText = coordinateValue.ToString();
        if (string.IsNullOrWhiteSpace(coordinateText))
        {
            return null;
        }

        var parts = coordinateText
            .Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(ParseRational)
            .ToArray();

        if (parts.Length < 3 || parts.Any(part => part is null))
        {
            return null;
        }

        var coordinate = parts[0]!.Value + parts[1]!.Value / 60d + parts[2]!.Value / 3600d;
        var reference = profile.GetValue(referenceTag)?.Value?.ToString();
        if (reference is "S" or "W")
        {
            coordinate *= -1;
        }

        return coordinate;
    }

    private static double? ParseRational(string value)
    {
        if (value.Contains('/'))
        {
            var parts = value.Split('/', 2, StringSplitOptions.TrimEntries);
            if (parts.Length == 2 &&
                double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var numerator) &&
                double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var denominator) &&
                denominator != 0)
            {
                return numerator / denominator;
            }
        }

        return double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }
}