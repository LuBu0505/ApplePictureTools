using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Core.Abstractions;

public interface IImageContentRecognizer
{
    Task<string?> RecognizeAsync(string imagePath, AiRecognitionOptions options, CancellationToken cancellationToken);
}