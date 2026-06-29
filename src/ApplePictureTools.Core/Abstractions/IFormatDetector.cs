using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Core.Abstractions;

public interface IFormatDetector
{
    Task<MediaFileType> DetectAsync(string filePath, CancellationToken cancellationToken);
}