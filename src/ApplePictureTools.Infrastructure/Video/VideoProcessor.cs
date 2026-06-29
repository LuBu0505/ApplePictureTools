using ApplePictureTools.Core.Abstractions;

namespace ApplePictureTools.Infrastructure.Video;

public sealed class VideoProcessor : IVideoProcessor
{
    public async Task<string> CopyVideoAsync(
        string sourcePath,
        string outputPath,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);

        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        await using var source = File.OpenRead(sourcePath);
        await using var destination = File.Create(outputPath);
        await source.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);

        return outputPath;
    }
}