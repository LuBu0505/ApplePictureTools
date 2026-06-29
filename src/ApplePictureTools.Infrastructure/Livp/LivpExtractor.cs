using System.IO.Compression;
using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Infrastructure.Livp;

public sealed class LivpExtractor : ILivpExtractor
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".heic",
        ".heif",
        ".jpg",
        ".jpeg"
    };

    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mov",
        ".mp4"
    };

    public async Task<LivpExtractResult> ExtractAsync(
        string sourcePath,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);

        Directory.CreateDirectory(workingDirectory);

        using var archive = ZipFile.OpenRead(sourcePath);
        var imageEntry = archive.Entries.FirstOrDefault(entry => ImageExtensions.Contains(Path.GetExtension(entry.FullName)));
        var videoEntry = archive.Entries.FirstOrDefault(entry => VideoExtensions.Contains(Path.GetExtension(entry.FullName)));

        return new LivpExtractResult
        {
            ImagePath = imageEntry is null
                ? null
                : await ExtractEntryAsync(imageEntry, workingDirectory, cancellationToken).ConfigureAwait(false),
            VideoPath = videoEntry is null
                ? null
                : await ExtractEntryAsync(videoEntry, workingDirectory, cancellationToken).ConfigureAwait(false)
        };
    }

    private static async Task<string> ExtractEntryAsync(
        ZipArchiveEntry entry,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var extension = Path.GetExtension(entry.FullName);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var outputPath = Path.Combine(workingDirectory, fileName);

        await using var source = entry.Open();
        await using var destination = File.Create(outputPath);
        await source.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);

        return outputPath;
    }
}