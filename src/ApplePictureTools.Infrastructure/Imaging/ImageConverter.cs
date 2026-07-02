using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;
using ImageMagick;
using ImageMagick.Drawing;
using System.Text;

namespace ApplePictureTools.Infrastructure.Imaging;

public sealed class ImageConverter : IImageConverter
{
    private static readonly string[] PreferredFontPaths =
    [
        @"C:\Windows\Fonts\msyh.ttc",
        @"C:\Windows\Fonts\simhei.ttf",
        @"C:\Windows\Fonts\arial.ttf"
    ];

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

        if (editOptions.EnableCrop && editOptions.CropWidth > 0 && editOptions.CropHeight > 0)
        {
            var x = Math.Clamp(editOptions.CropX, 0, Math.Max(0, (int)image.Width - 1));
            var y = Math.Clamp(editOptions.CropY, 0, Math.Max(0, (int)image.Height - 1));
            var width = Math.Min(editOptions.CropWidth, (int)image.Width - x);
            var height = Math.Min(editOptions.CropHeight, (int)image.Height - y);

            if (width > 0 && height > 0)
            {
                image.Crop(new MagickGeometry(x, y, (uint)width, (uint)height));
                image.ResetPage();
            }
        }

        if (editOptions.MaxWidth > 0 || editOptions.MaxHeight > 0)
        {
            ResizeProportionally(image, editOptions.MaxWidth, editOptions.MaxHeight);
        }

        ApplyColorEdits(image, editOptions);

        if (editOptions.EnableMetadataOverlay && !string.IsNullOrWhiteSpace(editOptions.MetadataOverlayText))
        {
            if (editOptions.MetadataDisplayMode == MetadataDisplayMode.ExtendCanvas)
            {
                AddMetadataExtension(image, editOptions);
            }
            else
            {
                DrawMetadataOverlay(image, editOptions);
            }
        }

        if (!string.IsNullOrWhiteSpace(editOptions.WatermarkText))
        {
            DrawWatermark(image, editOptions);
        }
    }

    private static void DrawWatermark(MagickImage image, ImageEditOptions editOptions)
    {
        var watermarkText = editOptions.WatermarkText?.Trim();
        if (string.IsNullOrWhiteSpace(watermarkText))
        {
            return;
        }

        var watermarkFontSize = ResolveWatermarkFontSize(image, editOptions);
        var estimatedTextWidth = Math.Min(
            Math.Max(160, watermarkText.Length * watermarkFontSize),
            Math.Max(160, (int)image.Width - 32));
        var panelPadding = Math.Max(12, watermarkFontSize / 2);
        var panelWidth = Math.Min((int)image.Width - 24, estimatedTextWidth + panelPadding * 2);
        var panelHeight = watermarkFontSize + panelPadding * 2;
        var borderWidth = Math.Max(2, watermarkFontSize / 18);
        var cornerRadius = Math.Max(8, watermarkFontSize / 3);
        var watermarkCanvas = new MagickImage(MagickColors.Transparent, (uint)panelWidth, (uint)panelHeight);
        var textX = panelPadding;
        var textY = panelPadding + watermarkFontSize;

        var drawables = new Drawables();
        ApplyReadableFont(drawables);

        drawables
            .FillColor(MagickColors.Black)
            .FillOpacity(new Percentage(55))
            .StrokeColor(MagickColors.White)
            .StrokeWidth(borderWidth)
            .RoundRectangle(borderWidth, borderWidth, panelWidth - borderWidth, panelHeight - borderWidth, cornerRadius, cornerRadius)
            .FillOpacity(new Percentage(100))
            .FontPointSize(watermarkFontSize)
            .FillColor(MagickColors.White)
            .StrokeColor(MagickColors.Black)
            .StrokeWidth(1)
            .Text(textX, textY, watermarkText)
            .Draw(watermarkCanvas);

        if (Math.Abs(editOptions.WatermarkAngle) > 0.1)
        {
            watermarkCanvas.BackgroundColor = MagickColors.Transparent;
            watermarkCanvas.Rotate(editOptions.WatermarkAngle);
        }

        var centerX = Math.Clamp(editOptions.WatermarkXRatio, 0, 1) * image.Width;
        var centerY = Math.Clamp(editOptions.WatermarkYRatio, 0, 1) * image.Height;
        var x = Math.Clamp((int)Math.Round(centerX - watermarkCanvas.Width / 2d), 0, Math.Max(0, (int)image.Width - (int)watermarkCanvas.Width));
        var y = Math.Clamp((int)Math.Round(centerY - watermarkCanvas.Height / 2d), 0, Math.Max(0, (int)image.Height - (int)watermarkCanvas.Height));
        image.Composite(watermarkCanvas, x, y, CompositeOperator.Over);
    }

    private static int ResolveWatermarkFontSize(MagickImage image, ImageEditOptions editOptions)
    {
        if (editOptions.WatermarkFontSize > 0)
        {
            return Math.Max(18, editOptions.WatermarkFontSize);
        }

        return Math.Clamp((int)Math.Round(image.Height * 0.055), 18, Math.Max(18, (int)Math.Round(image.Height * 0.12)));
    }

    private static void ApplyColorEdits(MagickImage image, ImageEditOptions editOptions)
    {
        switch (editOptions.ColorMode)
        {
            case ImageColorMode.Grayscale:
                image.Grayscale(PixelIntensityMethod.Rec709Luma);
                break;
            case ImageColorMode.Sepia:
                image.SepiaTone(new Percentage(80));
                break;
            case ImageColorMode.Warm:
                image.Modulate(new Percentage(105), new Percentage(112), new Percentage(96));
                break;
            case ImageColorMode.Cool:
                image.Modulate(new Percentage(98), new Percentage(104), new Percentage(108));
                break;
        }

        if (editOptions.Brightness != 0 || editOptions.Saturation != 0)
        {
            image.Modulate(
                new Percentage(Math.Clamp(100 + editOptions.Brightness, 1, 200)),
                new Percentage(Math.Clamp(100 + editOptions.Saturation, 1, 200)),
                new Percentage(100));
        }

        if (editOptions.Contrast != 0)
        {
            image.BrightnessContrast(new Percentage(0), new Percentage(Math.Clamp(editOptions.Contrast, -80, 80)));
        }
    }

    private static void ResizeProportionally(MagickImage image, int maxWidth, int maxHeight)
    {
        var widthRatio = maxWidth > 0 ? maxWidth / (double)image.Width : double.PositiveInfinity;
        var heightRatio = maxHeight > 0 ? maxHeight / (double)image.Height : double.PositiveInfinity;
        var scale = Math.Min(widthRatio, heightRatio);

        if (double.IsInfinity(scale) || scale <= 0 || scale >= 1)
        {
            return;
        }

        var targetWidth = Math.Max(1, (uint)Math.Round(image.Width * scale));
        var targetHeight = Math.Max(1, (uint)Math.Round(image.Height * scale));
        image.Resize(new MagickGeometry(targetWidth, targetHeight) { IgnoreAspectRatio = false });
    }

    private static void DrawMetadataOverlay(MagickImage image, ImageEditOptions editOptions)
    {
        var fontSize = Math.Clamp(editOptions.MetadataFontSize <= 0 ? 28 : editOptions.MetadataFontSize, 12, 64);
        var lines = WrapLines(editOptions.MetadataOverlayText!, image.Width, fontSize);
        var overlayHeight = Math.Max(48, (int)Math.Round(image.Height / 5d));
        var lineHeight = fontSize + 8;
        var y = (int)image.Height - overlayHeight;
        var opacity = Math.Clamp(editOptions.MetadataOverlayOpacity, 0.1, 0.9);
        var leftPadding = 24;

        var drawables = new Drawables();
        ApplyReadableFont(drawables);

        drawables
            .FillColor(MagickColors.Black)
            .FillOpacity(new Percentage(opacity * 100))
            .Rectangle(0, y, (int)image.Width, (int)image.Height)
            .FillOpacity(new Percentage(100))
            .FillColor(MagickColors.White)
            .FontPointSize(fontSize);

        var textY = y + Math.Max(fontSize + 14, (overlayHeight - (lines.Count * lineHeight)) / 2 + fontSize);
        foreach (var line in lines)
        {
            drawables.Text(leftPadding, textY, line);
            textY += lineHeight;
        }

        drawables.Draw(image);
    }

    private static void AddMetadataExtension(MagickImage image, ImageEditOptions editOptions)
    {
        var extensionHeight = Math.Max(80, editOptions.MetadataExtensionHeight);
        var originalHeight = image.Height;
        var fontSize = Math.Clamp(editOptions.MetadataFontSize <= 0 ? 28 : editOptions.MetadataFontSize, 12, 64);
        var lines = WrapLines(editOptions.MetadataOverlayText!, image.Width, fontSize);
        image.Extent(image.Width, image.Height + (uint)extensionHeight, Gravity.North, MagickColors.White);

        var lineHeight = fontSize + 8;
        var drawables = new Drawables();
        ApplyReadableFont(drawables);

        drawables
            .FillColor(MagickColors.Black)
            .FontPointSize(fontSize);

        var textY = (int)originalHeight + 34;
        foreach (var line in lines.Take(Math.Max(1, (extensionHeight - 24) / lineHeight)))
        {
            drawables.Text(24, textY, line);
            textY += lineHeight;
        }

        drawables.Draw(image);
    }

    private static IReadOnlyList<string> WrapLines(string text, uint imageWidth, int fontSize)
    {
        var maxChars = Math.Max(16, (int)(imageWidth / Math.Max(10, fontSize * 0.62)));
        var lines = new List<string>();

        foreach (var rawLine in text.Replace("\r", string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var current = new StringBuilder();
            foreach (var word in rawLine.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (current.Length + word.Length + 1 > maxChars && current.Length > 0)
                {
                    lines.Add(current.ToString());
                    current.Clear();
                }

                if (current.Length > 0)
                {
                    current.Append(' ');
                }

                current.Append(word);
            }

            if (current.Length > 0)
            {
                lines.Add(current.ToString());
            }
        }

        return lines.Count == 0 ? [text] : lines;
    }

    private static void ApplyReadableFont(Drawables drawables)
    {
        var fontPath = PreferredFontPaths.FirstOrDefault(File.Exists);
        if (fontPath is not null)
        {
            drawables.Font(fontPath);
        }
    }
}