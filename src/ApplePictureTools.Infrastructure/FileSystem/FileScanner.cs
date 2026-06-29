using ApplePictureTools.Core.Abstractions;

namespace ApplePictureTools.Infrastructure.FileSystem;

public sealed class FileScanner : IFileScanner
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".heic",
        ".heif",
        ".livp"
    };

    public Task<IReadOnlyList<string>> ScanFilesAsync(
        IReadOnlyList<string> inputPaths,
        bool recursive,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(inputPaths);

        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

        foreach (var inputPath in inputPaths.Where(path => !string.IsNullOrWhiteSpace(path)))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (File.Exists(inputPath))
            {
                AddIfCandidate(inputPath, files);
                continue;
            }

            if (!Directory.Exists(inputPath))
            {
                continue;
            }

            foreach (var filePath in Directory.EnumerateFiles(inputPath, "*.*", searchOption))
            {
                cancellationToken.ThrowIfCancellationRequested();
                AddIfCandidate(filePath, files);
            }
        }

        return Task.FromResult<IReadOnlyList<string>>(files.Order(StringComparer.OrdinalIgnoreCase).ToArray());
    }

    private static void AddIfCandidate(string filePath, ISet<string> files)
    {
        if (SupportedExtensions.Contains(Path.GetExtension(filePath)))
        {
            files.Add(Path.GetFullPath(filePath));
        }
    }
}