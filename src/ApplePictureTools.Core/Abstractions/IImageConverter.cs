using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Core.Abstractions;

public interface IImageConverter
{
    Task<string> ConvertAsync(
        string sourcePath,
        string outputPath,
        ImageOutputFormat outputFormat,
        ImageEditOptions editOptions,
        int quality,
        CancellationToken cancellationToken);
}