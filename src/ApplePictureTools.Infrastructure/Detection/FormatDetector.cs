using System.IO.Compression;
using System.Text;
using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Infrastructure.Detection;

public sealed class FormatDetector : IFormatDetector
{
    private static readonly HashSet<string> HeifCompatibleBrands = new(StringComparer.OrdinalIgnoreCase)
    {
        "heic",
        "heix",
        "hevc",
        "hevx",
        "mif1",
        "msf1"
    };

    public async Task<MediaFileType> DetectAsync(string filePath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return MediaFileType.Unsupported;
        }

        var extension = Path.GetExtension(filePath);

        if (extension.Equals(".livp", StringComparison.OrdinalIgnoreCase))
        {
            return IsReadableZip(filePath) ? MediaFileType.Livp : MediaFileType.Unsupported;
        }

        if (extension.Equals(".heic", StringComparison.OrdinalIgnoreCase))
        {
            return await LooksLikeHeifAsync(filePath, cancellationToken).ConfigureAwait(false)
                ? MediaFileType.Heic
                : MediaFileType.Unsupported;
        }

        if (extension.Equals(".heif", StringComparison.OrdinalIgnoreCase))
        {
            return await LooksLikeHeifAsync(filePath, cancellationToken).ConfigureAwait(false)
                ? MediaFileType.Heif
                : MediaFileType.Unsupported;
        }

        return MediaFileType.Unsupported;
    }

    private static bool IsReadableZip(string filePath)
    {
        try
        {
            using var archive = ZipFile.OpenRead(filePath);
            _ = archive.Entries.Count;
            return true;
        }
        catch (InvalidDataException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static async Task<bool> LooksLikeHeifAsync(string filePath, CancellationToken cancellationToken)
    {
        var buffer = new byte[64];

        await using var stream = File.OpenRead(filePath);
        var bytesRead = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);

        if (bytesRead < 12)
        {
            return false;
        }

        var marker = Encoding.ASCII.GetString(buffer, 4, 4);

        if (!marker.Equals("ftyp", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var brandText = Encoding.ASCII.GetString(buffer, 8, bytesRead - 8);
        return HeifCompatibleBrands.Any(brand => brandText.Contains(brand, StringComparison.OrdinalIgnoreCase));
    }
}