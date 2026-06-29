using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Core.Abstractions;

public interface ILivpExtractor
{
    Task<LivpExtractResult> ExtractAsync(
        string sourcePath,
        string workingDirectory,
        CancellationToken cancellationToken);
}