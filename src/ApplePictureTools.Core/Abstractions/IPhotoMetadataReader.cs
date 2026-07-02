using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Core.Abstractions;

public interface IPhotoMetadataReader
{
    Task<PhotoMetadata> ReadAsync(string imagePath, CancellationToken cancellationToken);
}