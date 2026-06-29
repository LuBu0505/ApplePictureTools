namespace ApplePictureTools.Core.Abstractions;

public interface IFileScanner
{
    Task<IReadOnlyList<string>> ScanFilesAsync(
        IReadOnlyList<string> inputPaths,
        bool recursive,
        CancellationToken cancellationToken);
}