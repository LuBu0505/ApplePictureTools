namespace ApplePictureTools.Core.Abstractions;

using ApplePictureTools.Core.Models;

public interface IVideoProcessor
{
    Task<string> CopyVideoAsync(
        string sourcePath,
        string outputPath,
        CancellationToken cancellationToken);

    Task<string> ConvertToMp4Async(
        string sourcePath,
        string outputPath,
        VideoTranscodeOptions options,
        CancellationToken cancellationToken);
}