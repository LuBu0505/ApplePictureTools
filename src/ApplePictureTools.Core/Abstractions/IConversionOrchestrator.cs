using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Core.Abstractions;

public interface IConversionOrchestrator
{
    Task ConvertAsync(
        IReadOnlyList<ConversionItem> items,
        ConversionOptions options,
        IProgress<ConversionProgress> progress,
        CancellationToken cancellationToken);
}