namespace ApplePictureTools.Core.Abstractions;

public interface IVideoProcessor
{
    Task<string> CopyVideoAsync(
        string sourcePath,
        string outputPath,
        CancellationToken cancellationToken);
}