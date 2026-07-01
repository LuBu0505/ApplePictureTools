using System.Collections.ObjectModel;
using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;

namespace ApplePictureTools.App.ViewModels;

public sealed class MainViewModel(
    IFileScanner fileScanner,
    IFormatDetector formatDetector,
    IConversionOrchestrator conversionOrchestrator) : ObservableObject
{
    private readonly Dictionary<Guid, ConversionItemViewModel> itemsById = [];
    private CancellationTokenSource? conversionCancellation;
    private string? outputDirectory;
    private bool autoOutputDirectory = true;
    private bool includeSubdirectories = true;
    private bool isConverting;
    private int selectedImageOutputFormatIndex;
    private int selectedRotationIndex;
    private bool enableWatermark;
    private string? watermarkText;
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
        set => SetProperty(ref watermarkText, value);
    }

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
                ImageEdits = new ImageEditOptions
                {
                    RotationDegrees = SelectedRotationIndex switch
                    {
                        1 => 90,
                        2 => 180,
                        3 => 270,
                        _ => 0
                    },
                    WatermarkText = EnableWatermark ? WatermarkText : null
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
            await conversionOrchestrator.ConvertAsync(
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

    private static bool IsTerminalStatus(ConversionItemViewModel item)
        => item.Model.Status is ConversionStatus.Success or ConversionStatus.Failed or ConversionStatus.Skipped or ConversionStatus.Canceled;
}