using System.Collections.ObjectModel;
using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;
using Microsoft.Extensions.DependencyInjection;

namespace ApplePictureTools.App.ViewModels;

public sealed class MainViewModel(
    IFileScanner fileScanner,
    IFormatDetector formatDetector,
    IServiceProvider serviceProvider) : ObservableObject
{
    private const string DefaultBaiduMapApiKey = "1ca21cccbd17d40a77a455cabf1d26ba";

    private readonly Dictionary<Guid, ConversionItemViewModel> itemsById = [];
    private IConversionOrchestrator ConversionOrchestrator => serviceProvider.GetRequiredService<IConversionOrchestrator>();
    private IImageConverter ImageConverter => serviceProvider.GetRequiredService<IImageConverter>();
    private IPhotoMetadataReader PhotoMetadataReader => serviceProvider.GetRequiredService<IPhotoMetadataReader>();
    private ILocationResolver LocationResolver => serviceProvider.GetRequiredService<ILocationResolver>();
    private IImageContentRecognizer ImageContentRecognizer => serviceProvider.GetRequiredService<IImageContentRecognizer>();
    private CancellationTokenSource? conversionCancellation;
    private string? outputDirectory;
    private bool autoOutputDirectory = true;
    private bool includeSubdirectories = true;
    private bool isConverting;
    private int selectedImageOutputFormatIndex;
    private int selectedRotationIndex;
    private bool enableWatermark;
    private string? watermarkText;
    private double watermarkXRatio = 0.78;
    private double watermarkYRatio = 0.82;
    private int watermarkAngle;
    private bool enableMetadataOverlay;
    private int selectedMetadataDisplayModeIndex;
    private int metadataOverlayOpacity = 58;
    private int metadataFontSize = 28;
    private string? manualImageDescription;
    private bool enableAddressLookup;
    private string? baiduMapApiKey = DefaultBaiduMapApiKey;
    private bool enableAiRecognition;
    private string? aiProviderName = "OpenAI Compatible";
    private string? aiEndpoint;
    private string? aiApiKey;
    private string aiModel = "gpt-4o-mini";
    private string aiPrompt = "请用一句简短中文描述这张照片的主要内容。";
    private bool enableCrop;
    private string? cropX;
    private string? cropY;
    private string? cropWidth;
    private string? cropHeight;
    private string? resizeMaxWidth;
    private string? resizeMaxHeight;
    private int selectedColorModeIndex;
    private int brightness;
    private int contrast;
    private int saturation;
    private string? editorSourcePath;
    private string? editorPreviewPath;
    private string? editorOutputPath;
    private string editorStatusMessage = "选择一张图片后开始编辑。";
    private int selectedVideoPresetIndex = 1;
    private int selectedVideoCrfIndex = 1;
    private int selectedLivePhotoOutputModeIndex;
    private bool convertMovToMp4;

    public ObservableCollection<ConversionItemViewModel> Items { get; } = [];

    public string? OutputDirectory
    {
        get => outputDirectory;
        set => SetProperty(ref outputDirectory, value);
    }

    public bool AutoOutputDirectory
    {
        get => autoOutputDirectory;
        set => SetProperty(ref autoOutputDirectory, value);
    }

    public bool IncludeSubdirectories
    {
        get => includeSubdirectories;
        set => SetProperty(ref includeSubdirectories, value);
    }

    public int SelectedImageOutputFormatIndex
    {
        get => selectedImageOutputFormatIndex;
        set => SetProperty(ref selectedImageOutputFormatIndex, value);
    }

    public int SelectedRotationIndex
    {
        get => selectedRotationIndex;
        set => SetProperty(ref selectedRotationIndex, value);
    }

    public bool EnableWatermark
    {
        get => enableWatermark;
        set => SetProperty(ref enableWatermark, value);
    }

    public string? WatermarkText
    {
        get => watermarkText;
        set
        {
            if (SetProperty(ref watermarkText, value))
            {
                OnPropertyChanged(nameof(WatermarkPreviewText));
            }
        }
    }

    public string WatermarkPreviewText => string.IsNullOrWhiteSpace(WatermarkText) ? "水印" : WatermarkText;

    public double WatermarkXRatio
    {
        get => watermarkXRatio;
        set => SetProperty(ref watermarkXRatio, Math.Clamp(value, 0, 1));
    }

    public double WatermarkYRatio
    {
        get => watermarkYRatio;
        set => SetProperty(ref watermarkYRatio, Math.Clamp(value, 0, 1));
    }

    public int WatermarkAngle
    {
        get => watermarkAngle;
        set => SetProperty(ref watermarkAngle, Math.Clamp(value, -45, 45));
    }

    public bool EnableMetadataOverlay
    {
        get => enableMetadataOverlay;
        set => SetProperty(ref enableMetadataOverlay, value);
    }

    public int SelectedMetadataDisplayModeIndex
    {
        get => selectedMetadataDisplayModeIndex;
        set => SetProperty(ref selectedMetadataDisplayModeIndex, value);
    }

    public int MetadataOverlayOpacity
    {
        get => metadataOverlayOpacity;
        set => SetProperty(ref metadataOverlayOpacity, Math.Clamp(value, 10, 90));
    }

    public int MetadataFontSize
    {
        get => metadataFontSize;
        set => SetProperty(ref metadataFontSize, Math.Clamp(value, 12, 64));
    }

    public string? ManualImageDescription
    {
        get => manualImageDescription;
        set => SetProperty(ref manualImageDescription, value);
    }

    public bool EnableAddressLookup
    {
        get => enableAddressLookup;
        set => SetProperty(ref enableAddressLookup, value);
    }

    public string? BaiduMapApiKey
    {
        get => baiduMapApiKey;
        set => SetProperty(ref baiduMapApiKey, value);
    }

    public bool EnableAiRecognition
    {
        get => enableAiRecognition;
        set => SetProperty(ref enableAiRecognition, value);
    }

    public string? AiProviderName
    {
        get => aiProviderName;
        set => SetProperty(ref aiProviderName, value);
    }

    public string? AiEndpoint
    {
        get => aiEndpoint;
        set => SetProperty(ref aiEndpoint, value);
    }

    public string? AiApiKey
    {
        get => aiApiKey;
        set => SetProperty(ref aiApiKey, value);
    }

    public string AiModel
    {
        get => aiModel;
        set => SetProperty(ref aiModel, string.IsNullOrWhiteSpace(value) ? "gpt-4o-mini" : value);
    }

    public string AiPrompt
    {
        get => aiPrompt;
        set => SetProperty(ref aiPrompt, string.IsNullOrWhiteSpace(value) ? "请用一句简短中文描述这张照片的主要内容。" : value);
    }

    public bool EnableCrop
    {
        get => enableCrop;
        set
        {
            if (SetProperty(ref enableCrop, value))
            {
                OnPropertyChanged(nameof(CropSelectionText));
            }
        }
    }

    public string? CropX
    {
        get => cropX;
        set
        {
            if (SetProperty(ref cropX, value))
            {
                OnPropertyChanged(nameof(CropSelectionText));
            }
        }
    }

    public string? CropY
    {
        get => cropY;
        set
        {
            if (SetProperty(ref cropY, value))
            {
                OnPropertyChanged(nameof(CropSelectionText));
            }
        }
    }

    public string? CropWidth
    {
        get => cropWidth;
        set
        {
            if (SetProperty(ref cropWidth, value))
            {
                OnPropertyChanged(nameof(CropSelectionText));
            }
        }
    }

    public string? CropHeight
    {
        get => cropHeight;
        set
        {
            if (SetProperty(ref cropHeight, value))
            {
                OnPropertyChanged(nameof(CropSelectionText));
            }
        }
    }

    public string? ResizeMaxWidth
    {
        get => resizeMaxWidth;
        set => SetProperty(ref resizeMaxWidth, value);
    }

    public string? ResizeMaxHeight
    {
        get => resizeMaxHeight;
        set => SetProperty(ref resizeMaxHeight, value);
    }

    public int SelectedColorModeIndex
    {
        get => selectedColorModeIndex;
        set => SetProperty(ref selectedColorModeIndex, value);
    }

    public int Brightness
    {
        get => brightness;
        set => SetProperty(ref brightness, Math.Clamp(value, -80, 80));
    }

    public int Contrast
    {
        get => contrast;
        set => SetProperty(ref contrast, Math.Clamp(value, -80, 80));
    }

    public int Saturation
    {
        get => saturation;
        set => SetProperty(ref saturation, Math.Clamp(value, -80, 80));
    }

    public string? EditorSourcePath
    {
        get => editorSourcePath;
        private set
        {
            if (SetProperty(ref editorSourcePath, value))
            {
                OnPropertyChanged(nameof(EditorFileName));
                OnPropertyChanged(nameof(CanEditImage));
            }
        }
    }

    public string? EditorPreviewPath
    {
        get => editorPreviewPath;
        private set => SetProperty(ref editorPreviewPath, value);
    }

    public string? EditorOutputPath
    {
        get => editorOutputPath;
        private set
        {
            if (SetProperty(ref editorOutputPath, value))
            {
                OnPropertyChanged(nameof(EditorOutputPathText));
            }
        }
    }

    public string EditorStatusMessage
    {
        get => editorStatusMessage;
        private set => SetProperty(ref editorStatusMessage, value);
    }

    public string EditorFileName => string.IsNullOrWhiteSpace(EditorSourcePath) ? "未选择图片" : Path.GetFileName(EditorSourcePath);
    public string EditorOutputPathText => string.IsNullOrWhiteSpace(EditorOutputPath) ? "保存文件：未保存" : $"保存文件：{EditorOutputPath}";
    public bool CanEditImage => !string.IsNullOrWhiteSpace(EditorSourcePath) && File.Exists(EditorSourcePath);
    public string CropSelectionText => EnableCrop && ParsePositiveInt(CropWidth) > 0 && ParsePositiveInt(CropHeight) > 0
        ? $"选区：X {ParseNonNegativeInt(CropX)}, Y {ParseNonNegativeInt(CropY)}, {ParsePositiveInt(CropWidth)} x {ParsePositiveInt(CropHeight)}"
        : "未选择裁剪区域";

    public int SelectedVideoPresetIndex
    {
        get => selectedVideoPresetIndex;
        set => SetProperty(ref selectedVideoPresetIndex, value);
    }

    public int SelectedVideoCrfIndex
    {
        get => selectedVideoCrfIndex;
        set => SetProperty(ref selectedVideoCrfIndex, value);
    }

    public int SelectedLivePhotoOutputModeIndex
    {
        get => selectedLivePhotoOutputModeIndex;
        set => SetProperty(ref selectedLivePhotoOutputModeIndex, value);
    }

    public bool ConvertMovToMp4
    {
        get => convertMovToMp4;
        set => SetProperty(ref convertMovToMp4, value);
    }

    public bool IsConverting
    {
        get => isConverting;
        private set
        {
            if (SetProperty(ref isConverting, value))
            {
                OnPropertyChanged(nameof(CanStart));
                OnPropertyChanged(nameof(CanEditInputs));
            }
        }
    }

    public bool CanStart => Items.Count > 0 && !IsConverting;
    public bool CanEditInputs => !IsConverting;
    public string TotalText => $"总数 {Items.Count}";
    public string SuccessText => $"成功 {Items.Count(item => item.Model.Status == ConversionStatus.Success)}";
    public string FailedText => $"失败 {Items.Count(item => item.Model.Status == ConversionStatus.Failed)}";
    public string SkippedText => $"跳过 {Items.Count(item => item.Model.Status == ConversionStatus.Skipped)}";
    public double ProgressValue => Items.Count == 0
        ? 0
        : Items.Count(IsTerminalStatus) * 100d / Items.Count;
    public string ProgressText => Items.Count == 0
        ? "等待导入文件"
        : $"进度 {Items.Count(IsTerminalStatus)}/{Items.Count}";
    public string StatusMessage { get; private set; } = "导入文件后开始转换。";

    public async Task AddInputPathsAsync(IEnumerable<string> inputPaths)
    {
        var paths = inputPaths.Where(path => !string.IsNullOrWhiteSpace(path)).ToArray();
        if (paths.Length == 0)
        {
            return;
        }

        var scannedFiles = await fileScanner.ScanFilesAsync(paths, IncludeSubdirectories, CancellationToken.None);
        var existingPaths = Items.Select(item => item.Model.SourcePath).ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (AutoOutputDirectory)
        {
            OutputDirectory = GetAutomaticOutputDirectory(paths);
        }

        foreach (var filePath in scannedFiles.Where(path => !existingPaths.Contains(path)))
        {
            var model = new ConversionItem { SourcePath = filePath };
            model.FileType = await formatDetector.DetectAsync(filePath, CancellationToken.None);

            var viewModel = new ConversionItemViewModel(model);
            Items.Add(viewModel);
            itemsById[model.Id] = viewModel;
        }

        NotifySummaryChanged();
        OnPropertyChanged(nameof(CanStart));
    }

    public async Task StartConversionAsync()
    {
        if (!CanStart)
        {
            return;
        }

        var itemsToConvert = Items
            .Where(item => item.Model.Status is ConversionStatus.Waiting or ConversionStatus.Failed)
            .Select(item => item.Model)
            .ToArray();

        if (itemsToConvert.Length == 0)
        {
            StatusMessage = Items.All(item => item.Model.Status == ConversionStatus.Success)
                ? "所有文件已转换完成，无需再次转换。"
                : "没有需要转换的失败或等待任务。";
            OnPropertyChanged(nameof(StatusMessage));
            return;
        }

        StatusMessage = $"准备转换 {itemsToConvert.Length} 个任务。";
        OnPropertyChanged(nameof(StatusMessage));

        IsConverting = true;
        conversionCancellation = new CancellationTokenSource();

        try
        {
            var options = new ConversionOptions
            {
                OutputDirectory = OutputDirectory,
                ImageOutputFormat = SelectedImageOutputFormatIndex == 1 ? ImageOutputFormat.Png : ImageOutputFormat.Jpeg,
                ImageEdits = BuildCurrentImageEditOptions(),
                BaiduMap = new BaiduMapOptions
                {
                    EnableAddressLookup = EnableAddressLookup,
                    ApiKey = BaiduMapApiKey
                },
                AiRecognition = new AiRecognitionOptions
                {
                    EnableRecognition = EnableAiRecognition,
                    ProviderName = AiProviderName,
                    Endpoint = AiEndpoint,
                    ApiKey = AiApiKey,
                    Model = AiModel,
                    Prompt = AiPrompt
                },
                ConvertMovToMp4 = ConvertMovToMp4,
                VideoTranscode = new VideoTranscodeOptions
                {
                    Preset = SelectedVideoPresetIndex switch
                    {
                        0 => "fast",
                        2 => "slow",
                        _ => "medium"
                    },
                    Crf = SelectedVideoCrfIndex switch
                    {
                        0 => 18,
                        2 => 23,
                        3 => 28,
                        _ => 20
                    }
                },
                LivePhotoOutputMode = SelectedLivePhotoOutputModeIndex switch
                {
                    1 => LivePhotoOutputMode.ComposeMp4,
                    2 => LivePhotoOutputMode.ComposeGif,
                    _ => LivePhotoOutputMode.ExtractImageAndVideo
                },
                MaxConcurrency = Math.Max(1, Math.Min(4, Environment.ProcessorCount / 2))
            };

            var progress = new Progress<ConversionProgress>(ApplyProgress);
            await ConversionOrchestrator.ConvertAsync(
                itemsToConvert,
                options,
                progress,
                conversionCancellation.Token);

            StatusMessage = "转换已完成。";
            OnPropertyChanged(nameof(StatusMessage));
        }
        finally
        {
            conversionCancellation?.Dispose();
            conversionCancellation = null;
            IsConverting = false;
            NotifySummaryChanged();
        }
    }

    public void CancelConversion()
    {
        conversionCancellation?.Cancel();
    }

    public void Clear()
    {
        if (IsConverting)
        {
            return;
        }

        Items.Clear();
        itemsById.Clear();
        NotifySummaryChanged();
        OnPropertyChanged(nameof(CanStart));
        StatusMessage = "列表已清空。";
        OnPropertyChanged(nameof(StatusMessage));
    }

    public async Task AddKnownCloudSyncFoldersAsync()
    {
        var candidateFolders = GetKnownCloudSyncFolders();
        await AddInputPathsAsync(candidateFolders);
    }

    public Task LoadEditorImageAsync(string imagePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);

        EditorSourcePath = imagePath;
        EditorPreviewPath = imagePath;
        EditorOutputPath = null;
        EditorStatusMessage = "图片已加载，调整编辑参数会自动更新预览。";
        return Task.CompletedTask;
    }

    public async Task<string> UpdateEditorPreviewAsync(CancellationToken cancellationToken = default)
    {
        if (!CanEditImage || EditorSourcePath is null)
        {
            throw new InvalidOperationException("请先选择一张图片。");
        }

        var previewDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ApplePictureTools",
            "EditorPreview");
        Directory.CreateDirectory(previewDirectory);

        var previewPath = Path.Combine(previewDirectory, $"preview-{Guid.NewGuid():N}.jpg");
        var editOptions = await BuildEditorImageEditOptionsAsync(EditorSourcePath, includeWatermark: false, cancellationToken).ConfigureAwait(false);
        await ImageConverter.ConvertAsync(EditorSourcePath, previewPath, ImageOutputFormat.Jpeg, editOptions, 90, cancellationToken)
            .ConfigureAwait(false);

        EditorPreviewPath = previewPath;
        EditorStatusMessage = "预览已更新。";
        return previewPath;
    }

    public async Task<string> SaveEditorImageAsync(CancellationToken cancellationToken = default)
    {
        if (!CanEditImage || EditorSourcePath is null)
        {
            throw new InvalidOperationException("请先选择一张图片。");
        }

        var sourceDirectory = Path.GetDirectoryName(EditorSourcePath) ?? Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        var outputDirectory = string.IsNullOrWhiteSpace(OutputDirectory)
            ? Path.Combine(sourceDirectory, "Edited")
            : OutputDirectory;
        Directory.CreateDirectory(outputDirectory);

        var extension = SelectedImageOutputFormatIndex == 1 ? ".png" : ".jpg";
        var outputPath = GetAvailableEditorOutputPath(outputDirectory, Path.GetFileNameWithoutExtension(EditorSourcePath), extension);
        var editOptions = await BuildEditorImageEditOptionsAsync(EditorSourcePath, includeWatermark: true, cancellationToken).ConfigureAwait(false);
        var savedPath = await ImageConverter.ConvertAsync(
                EditorSourcePath,
                outputPath,
                SelectedImageOutputFormatIndex == 1 ? ImageOutputFormat.Png : ImageOutputFormat.Jpeg,
                editOptions,
                90,
                cancellationToken)
            .ConfigureAwait(false);

        EditorPreviewPath = savedPath;
        EditorOutputPath = savedPath;
        EditorStatusMessage = "保存完成。";
        return savedPath;
    }

    public async Task GenerateEditorImageDescriptionAsync(CancellationToken cancellationToken = default)
    {
        if (!CanEditImage || EditorSourcePath is null)
        {
            throw new InvalidOperationException("请先选择一张图片。");
        }

        EditorStatusMessage = "正在调用 AI 生成图片描述。";
        var description = await ImageContentRecognizer.RecognizeAsync(
                EditorSourcePath,
                new AiRecognitionOptions
                {
                    EnableRecognition = true,
                    ProviderName = AiProviderName,
                    Endpoint = AiEndpoint,
                    ApiKey = AiApiKey,
                    Model = AiModel,
                    Prompt = AiPrompt
                },
                cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new InvalidOperationException("AI 没有返回可用的图片描述，请检查高级功能中的 AI 配置。");
        }

        ManualImageDescription = description.Trim();
        EditorStatusMessage = "AI 图片描述已生成，正在更新预览。";
    }

    public void ReportEditorPreviewError(string message)
    {
        EditorStatusMessage = $"自动预览失败：{message}";
    }

    public void BeginEditorCropSelection()
    {
        EditorStatusMessage = "请在左侧预览图上拖拽选择要保留的裁剪区域。";
    }

    public void ApplyEditorCropSelection(int x, int y, int width, int height)
    {
        CropX = Math.Max(0, x).ToString(System.Globalization.CultureInfo.InvariantCulture);
        CropY = Math.Max(0, y).ToString(System.Globalization.CultureInfo.InvariantCulture);
        CropWidth = Math.Max(1, width).ToString(System.Globalization.CultureInfo.InvariantCulture);
        CropHeight = Math.Max(1, height).ToString(System.Globalization.CultureInfo.InvariantCulture);
        EnableCrop = true;
        EditorStatusMessage = "裁剪区域已选择，正在更新预览。";
    }

    public void ClearEditorCropSelection()
    {
        EnableCrop = false;
        CropX = null;
        CropY = null;
        CropWidth = null;
        CropHeight = null;
        EditorStatusMessage = "裁剪区域已清除。";
    }

    private ImageEditOptions BuildCurrentImageEditOptions()
        => new()
        {
            RotationDegrees = SelectedRotationIndex switch
            {
                1 => 90,
                2 => 180,
                3 => 270,
                _ => 0
            },
            MaxWidth = ParsePositiveInt(ResizeMaxWidth),
            MaxHeight = ParsePositiveInt(ResizeMaxHeight),
            EnableCrop = EnableCrop,
            CropX = ParseNonNegativeInt(CropX),
            CropY = ParseNonNegativeInt(CropY),
            CropWidth = ParsePositiveInt(CropWidth),
            CropHeight = ParsePositiveInt(CropHeight),
            ColorMode = SelectedColorModeIndex switch
            {
                1 => ImageColorMode.Grayscale,
                2 => ImageColorMode.Sepia,
                3 => ImageColorMode.Warm,
                4 => ImageColorMode.Cool,
                _ => ImageColorMode.Original
            },
            Brightness = 0,
            Contrast = 0,
            Saturation = 0,
            WatermarkText = EnableWatermark ? WatermarkText : null,
            WatermarkXRatio = WatermarkXRatio,
            WatermarkYRatio = WatermarkYRatio,
            WatermarkAngle = WatermarkAngle,
            EnableMetadataOverlay = EnableMetadataOverlay,
            MetadataDisplayMode = SelectedMetadataDisplayModeIndex == 1 ? MetadataDisplayMode.ExtendCanvas : MetadataDisplayMode.TransparentOverlay,
            MetadataOverlayOpacity = MetadataOverlayOpacity / 100d,
            MetadataFontSize = MetadataFontSize
        };

    private async Task<ImageEditOptions> BuildEditorImageEditOptionsAsync(string sourcePath, bool includeWatermark, CancellationToken cancellationToken)
    {
        var editOptions = BuildCurrentImageEditOptions();
        if (!includeWatermark)
        {
            editOptions = new ImageEditOptions
            {
                RotationDegrees = editOptions.RotationDegrees,
                MaxWidth = editOptions.MaxWidth,
                MaxHeight = editOptions.MaxHeight,
                EnableCrop = editOptions.EnableCrop,
                CropX = editOptions.CropX,
                CropY = editOptions.CropY,
                CropWidth = editOptions.CropWidth,
                CropHeight = editOptions.CropHeight,
                ColorMode = editOptions.ColorMode,
                Brightness = editOptions.Brightness,
                Contrast = editOptions.Contrast,
                Saturation = editOptions.Saturation,
                EnableMetadataOverlay = editOptions.EnableMetadataOverlay,
                MetadataDisplayMode = editOptions.MetadataDisplayMode,
                MetadataOverlayOpacity = editOptions.MetadataOverlayOpacity,
                MetadataFontSize = editOptions.MetadataFontSize
            };
        }

        if (!editOptions.EnableMetadataOverlay)
        {
            return editOptions;
        }

        var metadata = await PhotoMetadataReader.ReadAsync(sourcePath, cancellationToken).ConfigureAwait(false);
        var takenAtText = metadata.TakenAt is { } takenAt
            ? takenAt.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss")
            : "无";
        var locationText = "无";

        if (metadata.Latitude is { } latitude && metadata.Longitude is { } longitude)
        {
            var address = await LocationResolver.ResolveAddressAsync(
                    latitude,
                    longitude,
                    new BaiduMapOptions { EnableAddressLookup = EnableAddressLookup, ApiKey = BaiduMapApiKey },
                    cancellationToken)
                .ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(address))
            {
                locationText = address;
            }
            else
            {
                locationText = $"{latitude:F6}, {longitude:F6}";
            }
        }

        var descriptionText = string.IsNullOrWhiteSpace(ManualImageDescription)
            ? "无"
            : ManualImageDescription.Trim();

        if (string.IsNullOrWhiteSpace(ManualImageDescription))
        {
            var aiDescription = await ImageContentRecognizer.RecognizeAsync(
                    sourcePath,
                    new AiRecognitionOptions
                    {
                        EnableRecognition = EnableAiRecognition,
                        ProviderName = AiProviderName,
                        Endpoint = AiEndpoint,
                        ApiKey = AiApiKey,
                        Model = AiModel,
                        Prompt = AiPrompt
                    },
                    cancellationToken)
                .ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(aiDescription))
            {
                descriptionText = aiDescription;
            }
        }

        var lines = new List<string>
        {
            $"时间：{takenAtText}",
            $"地点：{locationText}",
            $"描述：{descriptionText}"
        };

        return new ImageEditOptions
        {
            RotationDegrees = editOptions.RotationDegrees,
            MaxWidth = editOptions.MaxWidth,
            MaxHeight = editOptions.MaxHeight,
            EnableCrop = editOptions.EnableCrop,
            CropX = editOptions.CropX,
            CropY = editOptions.CropY,
            CropWidth = editOptions.CropWidth,
            CropHeight = editOptions.CropHeight,
            ColorMode = editOptions.ColorMode,
            Brightness = editOptions.Brightness,
            Contrast = editOptions.Contrast,
            Saturation = editOptions.Saturation,
            WatermarkText = editOptions.WatermarkText,
            WatermarkFontSize = editOptions.WatermarkFontSize,
            WatermarkXRatio = editOptions.WatermarkXRatio,
            WatermarkYRatio = editOptions.WatermarkYRatio,
            WatermarkAngle = editOptions.WatermarkAngle,
            EnableMetadataOverlay = editOptions.EnableMetadataOverlay,
            MetadataDisplayMode = editOptions.MetadataDisplayMode,
            MetadataOverlayOpacity = editOptions.MetadataOverlayOpacity,
            MetadataFontSize = editOptions.MetadataFontSize,
            MetadataExtensionHeight = editOptions.MetadataExtensionHeight,
            MetadataOverlayText = string.Join(Environment.NewLine, lines)
        };
    }

    private static IReadOnlyList<string> GetKnownCloudSyncFolders()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("OneDrive"),
            Path.Combine(userProfile, "OneDrive"),
            Path.Combine(userProfile, "iCloudDrive"),
            Path.Combine(pictures, "iCloud Photos"),
            Path.Combine(pictures, "iCloud Photos", "Photos")
        };

        return candidates
            .Where(path => !string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
            .Select(path => path!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private void ApplyProgress(ConversionProgress progress)
    {
        if (!itemsById.TryGetValue(progress.ItemId, out var item))
        {
            return;
        }

        item.Model.Status = progress.Status;
        item.Model.FileType = progress.FileType;
        item.Model.ErrorMessage = progress.ErrorMessage;
        item.Model.WarningMessage = progress.WarningMessage;
        item.Model.OutputPaths.Clear();
        item.Model.OutputPaths.AddRange(progress.OutputPaths);
        item.Refresh();
        NotifySummaryChanged();
    }

    private void NotifySummaryChanged()
    {
        OnPropertyChanged(nameof(TotalText));
        OnPropertyChanged(nameof(SuccessText));
        OnPropertyChanged(nameof(FailedText));
        OnPropertyChanged(nameof(SkippedText));
        OnPropertyChanged(nameof(ProgressValue));
        OnPropertyChanged(nameof(ProgressText));
    }

    private static string GetAutomaticOutputDirectory(IReadOnlyList<string> inputPaths)
    {
        var firstPath = inputPaths[0];
        var baseDirectory = Directory.Exists(firstPath)
            ? firstPath
            : Path.GetDirectoryName(firstPath) ?? firstPath;

        return Path.Combine(baseDirectory, "Converted");
    }

    private static int ParsePositiveInt(string? value)
        => int.TryParse(value, out var number) && number > 0 ? number : 0;

    private static int ParseNonNegativeInt(string? value)
        => int.TryParse(value, out var number) && number >= 0 ? number : 0;

    private static string GetAvailableEditorOutputPath(string outputDirectory, string baseFileName, string extension)
    {
        var index = 0;
        while (true)
        {
            var suffix = index == 0 ? "_edited" : $"_edited_{index}";
            var candidate = Path.Combine(outputDirectory, $"{baseFileName}{suffix}{extension}");
            if (!File.Exists(candidate))
            {
                return candidate;
            }

            index++;
        }
    }

    private static bool IsTerminalStatus(ConversionItemViewModel item)
        => item.Model.Status is ConversionStatus.Success or ConversionStatus.Failed or ConversionStatus.Skipped or ConversionStatus.Canceled;
}