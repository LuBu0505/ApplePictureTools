using ApplePictureTools.Core.Models;
using ApplePictureTools.Infrastructure.Imaging;
using ImageMagick;

namespace ApplePictureTools.Core.Tests;

public sealed class ImageConverterEditTests
{
    [Fact]
    public async Task ConvertAsync_DrawsWatermarkBackingPanel()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var sourcePath = Path.Combine(temporaryDirectory.Path, "source.jpg");
        var outputPath = Path.Combine(temporaryDirectory.Path, "watermark.jpg");
        using (var source = new MagickImage(MagickColors.White, 400, 300))
        {
            source.Write(sourcePath);
        }

        var converter = new ImageConverter();
        await converter.ConvertAsync(
            sourcePath,
            outputPath,
            ImageOutputFormat.Jpeg,
            new ImageEditOptions { WatermarkText = "编码者卢布" },
            90,
            CancellationToken.None);

        using var output = new MagickImage(outputPath);
        var panelPixel = output.GetPixels().GetPixel(360, 260)!.ToColor()!;
        Assert.True(panelPixel.R < 245 || panelPixel.G < 245 || panelPixel.B < 245);
    }

    [Fact]
    public async Task ConvertAsync_ScalesDefaultWatermarkForHighResolutionImages()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var sourcePath = Path.Combine(temporaryDirectory.Path, "source.jpg");
        var outputPath = Path.Combine(temporaryDirectory.Path, "watermark.jpg");
        using (var source = new MagickImage(MagickColors.White, 2000, 1500))
        {
            source.Write(sourcePath);
        }

        var converter = new ImageConverter();
        await converter.ConvertAsync(
            sourcePath,
            outputPath,
            ImageOutputFormat.Jpeg,
            new ImageEditOptions { WatermarkText = "编码者卢布" },
            90,
            CancellationToken.None);

        using var output = new MagickImage(outputPath);
        var scaledPanelPixel = output.GetPixels().GetPixel(1560, 1300)!.ToColor()!;
        Assert.True(scaledPanelPixel.R < 245 || scaledPanelPixel.G < 245 || scaledPanelPixel.B < 245);
    }

    [Fact]
    public async Task ConvertAsync_DrawsMetadataOverlayPanel()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var sourcePath = Path.Combine(temporaryDirectory.Path, "source.jpg");
        var outputPath = Path.Combine(temporaryDirectory.Path, "overlay.jpg");
        using (var source = new MagickImage(MagickColors.White, 400, 300))
        {
            source.Write(sourcePath);
        }

        var converter = new ImageConverter();
        await converter.ConvertAsync(
            sourcePath,
            outputPath,
            ImageOutputFormat.Jpeg,
            new ImageEditOptions
            {
                EnableMetadataOverlay = true,
                MetadataOverlayText = "时间：\n地点：",
                MetadataOverlayOpacity = 0.58
            },
            90,
            CancellationToken.None);

        using var output = new MagickImage(outputPath);
        var overlayPixel = output.GetPixels().GetPixel(200, 260)!.ToColor()!;
        Assert.True(overlayPixel.R < 245 || overlayPixel.G < 245 || overlayPixel.B < 245);
    }

    [Fact]
    public async Task ConvertAsync_ResizesProportionallyWithoutUpscaling()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var largeSourcePath = Path.Combine(temporaryDirectory.Path, "large.jpg");
        var largeOutputPath = Path.Combine(temporaryDirectory.Path, "large-output.jpg");
        var smallSourcePath = Path.Combine(temporaryDirectory.Path, "small.jpg");
        var smallOutputPath = Path.Combine(temporaryDirectory.Path, "small-output.jpg");
        using (var largeSource = new MagickImage(MagickColors.White, 800, 400))
        {
            largeSource.Write(largeSourcePath);
        }

        using (var smallSource = new MagickImage(MagickColors.White, 200, 100))
        {
            smallSource.Write(smallSourcePath);
        }

        var converter = new ImageConverter();
        await converter.ConvertAsync(
            largeSourcePath,
            largeOutputPath,
            ImageOutputFormat.Jpeg,
            new ImageEditOptions { MaxWidth = 300, MaxHeight = 300 },
            90,
            CancellationToken.None);
        await converter.ConvertAsync(
            smallSourcePath,
            smallOutputPath,
            ImageOutputFormat.Jpeg,
            new ImageEditOptions { MaxWidth = 500, MaxHeight = 500 },
            90,
            CancellationToken.None);

        using var largeOutput = new MagickImage(largeOutputPath);
        using var smallOutput = new MagickImage(smallOutputPath);
        Assert.Equal(300u, largeOutput.Width);
        Assert.Equal(150u, largeOutput.Height);
        Assert.Equal(200u, smallOutput.Width);
        Assert.Equal(100u, smallOutput.Height);
    }
}
