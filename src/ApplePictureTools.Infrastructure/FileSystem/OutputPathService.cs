using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Infrastructure.FileSystem;

public sealed class OutputPathService : IOutputPathService
{
    public string GetOutputDirectory(string sourcePath, ConversionOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentNullException.ThrowIfNull(options);

        if (!string.IsNullOrWhiteSpace(options.OutputDirectory))
        {
            return Path.GetFullPath(options.OutputDirectory);
        }

        var sourceDirectory = Path.GetDirectoryName(Path.GetFullPath(sourcePath))
            ?? Environment.CurrentDirectory;

        return Path.Combine(sourceDirectory, "Converted");
    }

    public string GetAvailableFilePath(string outputDirectory, string baseFileName, string extension)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseFileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(extension);

        Directory.CreateDirectory(outputDirectory);

        var normalizedExtension = extension.StartsWith('.') ? extension : $".{extension}";
        var candidate = Path.Combine(outputDirectory, $"{baseFileName}{normalizedExtension}");

        if (!File.Exists(candidate))
        {
            return candidate;
        }

        for (var index = 1; index < int.MaxValue; index++)
        {
            candidate = Path.Combine(outputDirectory, $"{baseFileName}_{index}{normalizedExtension}");

            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new IOException($"Unable to allocate an output path for {baseFileName}{normalizedExtension}.");
    }
}