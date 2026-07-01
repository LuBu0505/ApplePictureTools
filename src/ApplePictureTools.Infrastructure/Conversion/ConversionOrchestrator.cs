using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Infrastructure.Conversion;

public sealed class ConversionOrchestrator(
    IFormatDetector formatDetector,
    IImageConverter imageConverter,
    ILivpExtractor livpExtractor,
    IVideoProcessor videoProcessor,
    IOutputPathService outputPathService) : IConversionOrchestrator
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
        var convertedPath = await imageConverter.ConvertAsync(
            sourcePath,
            outputPathService.GetAvailableFilePath(outputDirectory, baseFileName, outputExtension),
            options.ImageOutputFormat,
            options.ImageEdits,
            options.JpegQuality,
            cancellationToken).ConfigureAwait(false);

        item.OutputPaths.Add(convertedPath);
    }

    private static string GetWorkingDirectory(Guid itemId)
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ApplePictureTools",
            "Temp",
            itemId.ToString("N"));

    private static bool HasImageEdits(ImageEditOptions editOptions)
        => editOptions.RotationDegrees != 0 || !string.IsNullOrWhiteSpace(editOptions.WatermarkText);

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