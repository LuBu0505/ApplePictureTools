using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Infrastructure.Conversion;

public sealed class ConversionOrchestrator(
    IFormatDetector formatDetector,
    IImageConverter imageConverter,
    ILivpExtractor livpExtractor,
    IVideoProcessor videoProcessor,
    IOutputPathService outputPathService,
    IPhotoMetadataReader photoMetadataReader,
    ILocationResolver locationResolver,
    IImageContentRecognizer imageContentRecognizer) : IConversionOrchestrator
{
    public async Task ConvertAsync(
        IReadOnlyList<ConversionItem> items,
        ConversionOptions options,
        IProgress<ConversionProgress> progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(progress);

        using var semaphore = new SemaphoreSlim(Math.Max(1, options.MaxConcurrency));
        var tasks = items.Select(item => ConvertItemAsync(item, options, semaphore, progress, cancellationToken));
        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    private async Task ConvertItemAsync(
        ConversionItem item,
        ConversionOptions options,
        SemaphoreSlim semaphore,
        IProgress<ConversionProgress> progress,
        CancellationToken cancellationToken)
    {
        await semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            item.Status = ConversionStatus.Scanning;
            progress.Report(ToProgress(item));

            item.FileType = await formatDetector.DetectAsync(item.SourcePath, cancellationToken).ConfigureAwait(false);

            if (item.FileType is MediaFileType.Unsupported or MediaFileType.Unknown)
            {
                item.Status = ConversionStatus.Skipped;
                item.ErrorMessage = "不支持的文件格式。";
                progress.Report(ToProgress(item));
                return;
            }

            item.Status = ConversionStatus.Converting;
            item.ErrorMessage = null;
            item.WarningMessage = null;
            item.OutputPaths.Clear();
            progress.Report(ToProgress(item));

            await ConvertDetectedItemAsync(item, options, cancellationToken).ConfigureAwait(false);

            item.Status = ConversionStatus.Success;
            progress.Report(ToProgress(item));
        }
        catch (OperationCanceledException)
        {
            item.Status = ConversionStatus.Canceled;
            item.ErrorMessage = "已取消。";
            progress.Report(ToProgress(item));
        }
        catch (Exception ex)
        {
            item.Status = ConversionStatus.Failed;
            item.ErrorMessage = ex.Message;
            progress.Report(ToProgress(item));
        }
        finally
        {
            semaphore.Release();
        }
    }

    private async Task ConvertDetectedItemAsync(
        ConversionItem item,
        ConversionOptions options,
        CancellationToken cancellationToken)
    {
        var outputDirectory = outputPathService.GetOutputDirectory(item.SourcePath, options);
        var baseFileName = Path.GetFileNameWithoutExtension(item.SourcePath);

        switch (item.FileType)
        {
            case MediaFileType.Heic:
            case MediaFileType.Heif:
                await ConvertImageAsync(item.SourcePath, outputDirectory, baseFileName, options, item, cancellationToken)
                    .ConfigureAwait(false);
                break;

            case MediaFileType.Livp:
                await ConvertLivpAsync(item, outputDirectory, baseFileName, options, cancellationToken)
                    .ConfigureAwait(false);
                break;

            default:
                item.Status = ConversionStatus.Skipped;
                item.ErrorMessage = "不支持的文件格式。";
                break;
        }
    }

    private async Task ConvertLivpAsync(
        ConversionItem item,
        string outputDirectory,
        string baseFileName,
        ConversionOptions options,
        CancellationToken cancellationToken)
    {
        var workingDirectory = GetWorkingDirectory(item.Id);

        try
        {
            if (Directory.Exists(workingDirectory))
            {
                Directory.Delete(workingDirectory, recursive: true);
            }

            var extractResult = await livpExtractor.ExtractAsync(item.SourcePath, workingDirectory, cancellationToken)
                .ConfigureAwait(false);

            if (extractResult.ImagePath is not null)
            {
                await ProcessLivpImageAsync(extractResult.ImagePath, outputDirectory, baseFileName, options, item, cancellationToken)
                    .ConfigureAwait(false);
            }

            if (extractResult.VideoPath is not null)
            {
                await ProcessLivpVideoAsync(extractResult.VideoPath, outputDirectory, baseFileName, options, item, cancellationToken)
                    .ConfigureAwait(false);
            }

            if (item.OutputPaths.Count == 0)
            {
                throw new InvalidDataException("LIVP 文件中未找到可提取的图片或视频。");
            }

            if (extractResult.ImagePath is null)
            {
                item.WarningMessage = "未在 LIVP 中找到图片，已提取视频。";
            }
            else if (extractResult.VideoPath is null)
            {
                item.WarningMessage = "未在 LIVP 中找到视频，已提取图片。";
            }
        }
        finally
        {
            TryDeleteDirectory(workingDirectory);
        }
    }

    private async Task ProcessLivpImageAsync(
        string imagePath,
        string outputDirectory,
        string baseFileName,
        ConversionOptions options,
        ConversionItem item,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(imagePath);

        if (extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
        {
            if (options.ImageOutputFormat == ImageOutputFormat.Jpeg && !HasImageEdits(options.ImageEdits))
            {
                var outputPath = outputPathService.GetAvailableFilePath(outputDirectory, baseFileName, ".jpg");
                File.Copy(imagePath, outputPath);
                item.OutputPaths.Add(outputPath);
                return;
            }
        }

        await ConvertImageAsync(imagePath, outputDirectory, baseFileName, options, item, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task ProcessLivpVideoAsync(
        string videoPath,
        string outputDirectory,
        string baseFileName,
        ConversionOptions options,
        ConversionItem item,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(videoPath);
        var shouldConvertToMp4 = options.ConvertMovToMp4 && extension.Equals(".mov", StringComparison.OrdinalIgnoreCase);
        var outputExtension = shouldConvertToMp4 || extension.Equals(".mp4", StringComparison.OrdinalIgnoreCase) ? ".mp4" : ".mov";
        var outputPath = outputPathService.GetAvailableFilePath(outputDirectory, baseFileName, outputExtension);
        var processedPath = shouldConvertToMp4
            ? await videoProcessor.ConvertToMp4Async(videoPath, outputPath, options.VideoTranscode, cancellationToken).ConfigureAwait(false)
            : await videoProcessor.CopyVideoAsync(videoPath, outputPath, cancellationToken).ConfigureAwait(false);
        item.OutputPaths.Add(processedPath);
    }

    private async Task ConvertImageAsync(
        string sourcePath,
        string outputDirectory,
        string baseFileName,
        ConversionOptions options,
        ConversionItem item,
        CancellationToken cancellationToken)
    {
        var outputExtension = options.ImageOutputFormat == ImageOutputFormat.Png ? ".png" : ".jpg";
        var editOptions = await BuildImageEditOptionsAsync(sourcePath, options, cancellationToken).ConfigureAwait(false);
        var convertedPath = await imageConverter.ConvertAsync(
            sourcePath,
            outputPathService.GetAvailableFilePath(outputDirectory, baseFileName, outputExtension),
            options.ImageOutputFormat,
            editOptions,
            options.JpegQuality,
            cancellationToken).ConfigureAwait(false);

        item.OutputPaths.Add(convertedPath);
    }

    private async Task<ImageEditOptions> BuildImageEditOptionsAsync(
        string sourcePath,
        ConversionOptions options,
        CancellationToken cancellationToken)
    {
        if (!options.ImageEdits.EnableMetadataOverlay)
        {
            return options.ImageEdits;
        }

        var metadata = await photoMetadataReader.ReadAsync(sourcePath, cancellationToken).ConfigureAwait(false);
        var lines = new List<string>
        {
            metadata.TakenAt is { } takenAt
                ? $"拍摄时间：{takenAt.LocalDateTime:yyyy-MM-dd HH:mm:ss}"
                : "拍摄时间：无"
        };

        if (metadata.Latitude is { } latitude && metadata.Longitude is { } longitude)
        {
            lines.Add($"经纬度：{latitude:F6}, {longitude:F6}");
            var address = await locationResolver.ResolveAddressAsync(latitude, longitude, options.BaiduMap, cancellationToken)
                .ConfigureAwait(false);
            lines.Add(string.IsNullOrWhiteSpace(address) ? "地点：无" : $"地点：{address}");
        }
        else
        {
            lines.Add("经纬度：无");
            lines.Add("地点：无");
        }

        var imageDescription = await imageContentRecognizer.RecognizeAsync(sourcePath, options.AiRecognition, cancellationToken)
            .ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(imageDescription))
        {
            lines.Add($"AI识别：{imageDescription}");
        }

        return CopyImageEditOptions(options.ImageEdits, string.Join(Environment.NewLine, lines));
    }

    private static ImageEditOptions CopyImageEditOptions(ImageEditOptions source, string metadataOverlayText)
        => new()
        {
            RotationDegrees = source.RotationDegrees,
            MaxWidth = source.MaxWidth,
            MaxHeight = source.MaxHeight,
            EnableCrop = source.EnableCrop,
            CropX = source.CropX,
            CropY = source.CropY,
            CropWidth = source.CropWidth,
            CropHeight = source.CropHeight,
            ColorMode = source.ColorMode,
            Brightness = source.Brightness,
            Contrast = source.Contrast,
            Saturation = source.Saturation,
            WatermarkText = source.WatermarkText,
            WatermarkFontSize = source.WatermarkFontSize,
            EnableMetadataOverlay = source.EnableMetadataOverlay,
            MetadataDisplayMode = source.MetadataDisplayMode,
            MetadataOverlayOpacity = source.MetadataOverlayOpacity,
            MetadataFontSize = source.MetadataFontSize,
            MetadataExtensionHeight = source.MetadataExtensionHeight,
            MetadataOverlayText = metadataOverlayText
        };

    private static string GetWorkingDirectory(Guid itemId)
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ApplePictureTools",
            "Temp",
            itemId.ToString("N"));

    private static bool HasImageEdits(ImageEditOptions editOptions)
        => editOptions.RotationDegrees != 0 ||
           editOptions.MaxWidth > 0 ||
           editOptions.MaxHeight > 0 ||
           editOptions.EnableCrop ||
           editOptions.ColorMode != ImageColorMode.Original ||
           editOptions.Brightness != 0 ||
           editOptions.Contrast != 0 ||
           editOptions.Saturation != 0 ||
           editOptions.EnableMetadataOverlay ||
           !string.IsNullOrWhiteSpace(editOptions.WatermarkText);

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static ConversionProgress ToProgress(ConversionItem item)
        => new(item.Id, item.Status, item.FileType, item.OutputPaths, item.ErrorMessage, item.WarningMessage);
}