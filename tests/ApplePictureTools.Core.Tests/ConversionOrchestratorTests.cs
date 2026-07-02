using System.IO.Compression;
using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;
using ApplePictureTools.Infrastructure.Conversion;
using ApplePictureTools.Infrastructure.Detection;
using ApplePictureTools.Infrastructure.FileSystem;
using ApplePictureTools.Infrastructure.Imaging;
using ApplePictureTools.Infrastructure.Livp;
using ApplePictureTools.Infrastructure.Video;

namespace ApplePictureTools.Core.Tests;

public sealed class ConversionOrchestratorTests
{
    [Fact]
    public async Task ConvertAsync_ConvertsHeicItemToJpeg()
    {
        using var temp = new TemporaryDirectory();
        var sourcePath = temp.CreateFile("IMG_0001.heic", CreateHeifHeader("heic"));
        var item = new ConversionItem { SourcePath = sourcePath };
        var orchestrator = CreateOrchestrator(imageConverter: new FakeImageConverter());

        await orchestrator.ConvertAsync(
            [item],
            new ConversionOptions { OutputDirectory = temp.Path },
            new Progress<ConversionProgress>(),
            CancellationToken.None);

        Assert.Equal(ConversionStatus.Success, item.Status);
        var outputPath = Assert.Single(item.OutputPaths);
        Assert.EndsWith(".jpg", outputPath, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(outputPath));
    }

    [Fact]
    public async Task ConvertAsync_ConvertsHeicItemToPng_WhenPngOutputIsSelected()
    {
        using var temp = new TemporaryDirectory();
        var sourcePath = temp.CreateFile("IMG_0001.heic", CreateHeifHeader("heic"));
        var item = new ConversionItem { SourcePath = sourcePath };
        var orchestrator = CreateOrchestrator(imageConverter: new FakeImageConverter());

        await orchestrator.ConvertAsync(
            [item],
            new ConversionOptions { OutputDirectory = temp.Path, ImageOutputFormat = ImageOutputFormat.Png },
            new Progress<ConversionProgress>(),
            CancellationToken.None);

        Assert.Equal(ConversionStatus.Success, item.Status);
        var outputPath = Assert.Single(item.OutputPaths);
        Assert.EndsWith(".png", outputPath, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(outputPath));
    }

    [Fact]
    public async Task ConvertAsync_PassesImageEditOptionsToConverter()
    {
        using var temp = new TemporaryDirectory();
        var sourcePath = temp.CreateFile("IMG_0001.heic", CreateHeifHeader("heic"));
        var item = new ConversionItem { SourcePath = sourcePath };
        var imageConverter = new FakeImageConverter();
        var orchestrator = CreateOrchestrator(imageConverter: imageConverter);

        await orchestrator.ConvertAsync(
            [item],
            new ConversionOptions
            {
                OutputDirectory = temp.Path,
                ImageEdits = new ImageEditOptions
                {
                    RotationDegrees = 90,
                    WatermarkText = "编码者卢布"
                }
            },
            new Progress<ConversionProgress>(),
            CancellationToken.None);

        Assert.Equal(90, imageConverter.LastEditOptions?.RotationDegrees);
        Assert.Equal("编码者卢布", imageConverter.LastEditOptions?.WatermarkText);
    }

    [Fact]
    public async Task ConvertAsync_AddsMetadataOverlayText_WhenEnabled()
    {
        using var temp = new TemporaryDirectory();
        var sourcePath = temp.CreateFile("IMG_0001.heic", CreateHeifHeader("heic"));
        var item = new ConversionItem { SourcePath = sourcePath };
        var imageConverter = new FakeImageConverter();
        var orchestrator = CreateOrchestrator(
            imageConverter: imageConverter,
            photoMetadataReader: new FakePhotoMetadataReader(new PhotoMetadata
            {
                TakenAt = new DateTimeOffset(2026, 7, 2, 8, 30, 0, TimeSpan.Zero),
                Latitude = 39.908823,
                Longitude = 116.397470
            }),
            locationResolver: new FakeLocationResolver("北京市东城区"),
            imageContentRecognizer: new FakeImageContentRecognizer("一张城市照片"));

        await orchestrator.ConvertAsync(
            [item],
            new ConversionOptions
            {
                OutputDirectory = temp.Path,
                ImageEdits = new ImageEditOptions { EnableMetadataOverlay = true },
                BaiduMap = new BaiduMapOptions { EnableAddressLookup = true, ApiKey = "fake" },
                AiRecognition = new AiRecognitionOptions { EnableRecognition = true, Endpoint = "https://example.test", ApiKey = "fake" }
            },
            new Progress<ConversionProgress>(),
            CancellationToken.None);

        Assert.True(imageConverter.LastEditOptions?.EnableMetadataOverlay);
        Assert.Contains("拍摄时间", imageConverter.LastEditOptions?.MetadataOverlayText);
        Assert.Contains("北京市东城区", imageConverter.LastEditOptions?.MetadataOverlayText);
        Assert.Contains("一张城市照片", imageConverter.LastEditOptions?.MetadataOverlayText);
    }


    [Fact]
    public async Task ConvertAsync_ConvertsLivpJpegImage_WhenImageEditsAreEnabled()
    {
        using var temp = new TemporaryDirectory();
        var sourcePath = Path.Combine(temp.Path, "IMG_0002.livp");
        CreateLivp(sourcePath, includeImage: true, includeVideo: false);
        var item = new ConversionItem { SourcePath = sourcePath };
        var imageConverter = new FakeImageConverter();
        var orchestrator = CreateOrchestrator(imageConverter: imageConverter);

        await orchestrator.ConvertAsync(
            [item],
            new ConversionOptions
            {
                OutputDirectory = temp.Path,
                ImageEdits = new ImageEditOptions { WatermarkText = "编码者卢布" }
            },
            new Progress<ConversionProgress>(),
            CancellationToken.None);

        Assert.Equal(ConversionStatus.Success, item.Status);
        Assert.Equal("编码者卢布", imageConverter.LastEditOptions?.WatermarkText);
        Assert.Contains(item.OutputPaths, path => path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase));
    }


    [Fact]
    public async Task ConvertAsync_ConvertsLivpMovToMp4_WhenOptionIsEnabled()
    {
        using var temp = new TemporaryDirectory();
        var sourcePath = Path.Combine(temp.Path, "IMG_0002.livp");
        CreateLivp(sourcePath, includeImage: false, includeVideo: true);
        var item = new ConversionItem { SourcePath = sourcePath };
        var videoProcessor = new FakeVideoProcessor();
        var orchestrator = CreateOrchestrator(videoProcessor: videoProcessor);

        await orchestrator.ConvertAsync(
            [item],
            new ConversionOptions { OutputDirectory = temp.Path, ConvertMovToMp4 = true },
            new Progress<ConversionProgress>(),
            CancellationToken.None);

        Assert.Equal(ConversionStatus.Success, item.Status);
        Assert.True(videoProcessor.ConvertToMp4WasCalled);
        Assert.Contains(item.OutputPaths, path => path.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase));
    }


    [Fact]
    public async Task ConvertAsync_SkipsInvalidHeicContent()
    {
        using var temp = new TemporaryDirectory();
        var sourcePath = temp.CreateFile("IMG_0001.heic", [1, 2, 3, 4]);
        var item = new ConversionItem { SourcePath = sourcePath };
        var orchestrator = CreateOrchestrator(imageConverter: new FakeImageConverter());

        await orchestrator.ConvertAsync(
            [item],
            new ConversionOptions { OutputDirectory = temp.Path },
            new Progress<ConversionProgress>(),
            CancellationToken.None);

        Assert.Equal(ConversionStatus.Skipped, item.Status);
        Assert.Empty(item.OutputPaths);
        Assert.Equal("不支持的文件格式。", item.ErrorMessage);
    }

    [Fact]
    public async Task ConvertAsync_ExtractsLivpImageAndVideo()
    {
        using var temp = new TemporaryDirectory();
        var sourcePath = Path.Combine(temp.Path, "IMG_0002.livp");
        CreateLivp(sourcePath);
        var item = new ConversionItem { SourcePath = sourcePath };
        var orchestrator = CreateOrchestrator();

        await orchestrator.ConvertAsync(
            [item],
            new ConversionOptions { OutputDirectory = temp.Path },
            new Progress<ConversionProgress>(),
            CancellationToken.None);

        Assert.Equal(ConversionStatus.Success, item.Status);
        Assert.Contains(item.OutputPaths, path => path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(item.OutputPaths, path => path.EndsWith(".mov", StringComparison.OrdinalIgnoreCase));
        Assert.All(item.OutputPaths, path => Assert.True(File.Exists(path)));
    }

    [Fact]
    public async Task ConvertAsync_ReportsWarning_WhenLivpHasOnlyImage()
    {
        using var temp = new TemporaryDirectory();
        var sourcePath = Path.Combine(temp.Path, "IMG_0003.livp");
        CreateLivp(sourcePath, includeImage: true, includeVideo: false);
        var item = new ConversionItem { SourcePath = sourcePath };
        var orchestrator = CreateOrchestrator();

        await orchestrator.ConvertAsync(
            [item],
            new ConversionOptions { OutputDirectory = temp.Path },
            new Progress<ConversionProgress>(),
            CancellationToken.None);

        Assert.Equal(ConversionStatus.Success, item.Status);
        Assert.Null(item.ErrorMessage);
        Assert.Equal("未在 LIVP 中找到视频，已提取图片。", item.WarningMessage);
        Assert.Contains(item.OutputPaths, path => path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase));
    }

    private static ConversionOrchestrator CreateOrchestrator(
        IImageConverter? imageConverter = null,
        IVideoProcessor? videoProcessor = null,
        IPhotoMetadataReader? photoMetadataReader = null,
        ILocationResolver? locationResolver = null,
        IImageContentRecognizer? imageContentRecognizer = null)
        => new(
            new FormatDetector(),
            imageConverter ?? new ImageConverter(),
            new LivpExtractor(),
            videoProcessor ?? new VideoProcessor(),
            new OutputPathService(),
            photoMetadataReader ?? new FakePhotoMetadataReader(new PhotoMetadata()),
            locationResolver ?? new FakeLocationResolver(null),
            imageContentRecognizer ?? new FakeImageContentRecognizer(null));

    private static void CreateLivp(string livpPath, bool includeImage = true, bool includeVideo = true)
    {
        using var archive = ZipFile.Open(livpPath, ZipArchiveMode.Create);

        if (includeImage)
        {
            var imageEntry = archive.CreateEntry("IMG_0002.jpg");
            using var imageStream = imageEntry.Open();
            imageStream.Write(TestImages.OnePixelJpeg);
        }

        if (includeVideo)
        {
            var videoEntry = archive.CreateEntry("IMG_0002.mov");
            using var videoStream = videoEntry.Open();
            videoStream.Write([1, 2, 3, 4]);
        }
    }

    private static byte[] CreateHeifHeader(string brand)
    {
        var bytes = new byte[24];
        bytes[3] = 24;
        bytes[4] = (byte)'f';
        bytes[5] = (byte)'t';
        bytes[6] = (byte)'y';
        bytes[7] = (byte)'p';

        for (var index = 0; index < brand.Length; index++)
        {
            bytes[8 + index] = (byte)brand[index];
        }

        return bytes;
    }

    private sealed class FakeImageConverter : IImageConverter
    {
        public ImageEditOptions? LastEditOptions { get; private set; }

        public async Task<string> ConvertAsync(
            string sourcePath,
            string outputPath,
            ImageOutputFormat outputFormat,
            ImageEditOptions editOptions,
            int quality,
            CancellationToken cancellationToken)
        {
            LastEditOptions = editOptions;
            await File.WriteAllBytesAsync(outputPath, TestImages.OnePixelJpeg, cancellationToken);
            return outputPath;
        }
    }

    private sealed class FakeVideoProcessor : IVideoProcessor
    {
        public bool ConvertToMp4WasCalled { get; private set; }

        public async Task<string> CopyVideoAsync(
            string sourcePath,
            string outputPath,
            CancellationToken cancellationToken)
        {
            await File.WriteAllBytesAsync(outputPath, [1, 2, 3, 4], cancellationToken);
            return outputPath;
        }

        public async Task<string> ConvertToMp4Async(
            string sourcePath,
            string outputPath,
            VideoTranscodeOptions options,
            CancellationToken cancellationToken)
        {
            ConvertToMp4WasCalled = true;
            await File.WriteAllBytesAsync(outputPath, [1, 2, 3, 4], cancellationToken);
            return outputPath;
        }
    }

    private sealed class FakePhotoMetadataReader(PhotoMetadata metadata) : IPhotoMetadataReader
    {
        public Task<PhotoMetadata> ReadAsync(string imagePath, CancellationToken cancellationToken)
            => Task.FromResult(metadata);
    }

    private sealed class FakeLocationResolver(string? address) : ILocationResolver
    {
        public Task<string?> ResolveAddressAsync(double latitude, double longitude, BaiduMapOptions options, CancellationToken cancellationToken)
            => Task.FromResult(address);
    }

    private sealed class FakeImageContentRecognizer(string? description) : IImageContentRecognizer
    {
        public Task<string?> RecognizeAsync(string imagePath, AiRecognitionOptions options, CancellationToken cancellationToken)
            => Task.FromResult(description);
    }
}