using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;
using ImageMagick;
using ImageMagick.Drawing;

namespace ApplePictureTools.Infrastructure.Imaging;

public sealed class ImageConverter : IImageConverter
{
    public Task<string> ConvertAsync(
        string sourcePath,
        string outputPath,
        ImageOutputFormat outputFormat,
        ImageEditOptions editOptions,
        int quality,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        cancellationToken.ThrowIfCancellationRequested();

        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        using var image = new MagickImage(sourcePath);
    ApplyImageEdits(image, editOptions);
        image.Format = outputFormat switch
        {
            ImageOutputFormat.Png => MagickFormat.Png,
            _ => MagickFormat.Jpeg
        };

        if (outputFormat == ImageOutputFormat.Jpeg)
        {
            image.Quality = (uint)Math.Clamp(quality, 1, 100);
        }

        cancellationToken.ThrowIfCancellationRequested();
        image.Write(outputPath);

        return Task.FromResult(outputPath);
    }

    private static void ApplyImageEdits(MagickImage image, ImageEditOptions editOptions)
    {
        if (editOptions.RotationDegrees != 0)
        {
            image.Rotate(editOptions.RotationDegrees);
        }

        if (editOptions.MaxWidth > 0 || editOptions.MaxHeight > 0)
        {
            image.Resize(new MagickGeometry((uint)Math.Max(0, editOptions.MaxWidth), (uint)Math.Max(0, editOptions.MaxHeight)));
        }

        if (!string.IsNullOrWhiteSpace(editOptions.WatermarkText))
        {
            new Drawables()
                .Gravity(Gravity.Southeast)
                .FontPointSize(Math.Max(12, editOptions.WatermarkFontSize))
                .FillColor(MagickColors.White)
                .StrokeColor(MagickColors.Black)
                .StrokeWidth(1)
                .Text(18, 18, editOptions.WatermarkText)
                .Draw(image);
        }
    }
}