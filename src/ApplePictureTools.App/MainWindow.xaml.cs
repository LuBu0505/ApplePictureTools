using System.ComponentModel;
using ApplePictureTools.App.Services;
using ApplePictureTools.App.ViewModels;
using ImageMagick;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.System;
using WinRT.Interop;

namespace ApplePictureTools.App;

public sealed partial class MainWindow : Window
{
    private static readonly HashSet<string> AutoPreviewPropertyNames = new(StringComparer.Ordinal)
    {
        nameof(MainViewModel.SelectedImageOutputFormatIndex),
        nameof(MainViewModel.SelectedRotationIndex),
        nameof(MainViewModel.EnableWatermark),
        nameof(MainViewModel.WatermarkText),
        nameof(MainViewModel.EnableMetadataOverlay),
        nameof(MainViewModel.SelectedMetadataDisplayModeIndex),
        nameof(MainViewModel.MetadataOverlayOpacity),
        nameof(MainViewModel.MetadataFontSize),
        nameof(MainViewModel.ManualImageDescription),
        nameof(MainViewModel.EnableAddressLookup),
        nameof(MainViewModel.BaiduMapApiKey),
        nameof(MainViewModel.EnableAiRecognition),
        nameof(MainViewModel.AiProviderName),
        nameof(MainViewModel.AiEndpoint),
        nameof(MainViewModel.AiApiKey),
        nameof(MainViewModel.AiModel),
        nameof(MainViewModel.AiPrompt),
        nameof(MainViewModel.EnableCrop),
        nameof(MainViewModel.CropX),
        nameof(MainViewModel.CropY),
        nameof(MainViewModel.CropWidth),
        nameof(MainViewModel.CropHeight),
        nameof(MainViewModel.ResizeMaxWidth),
        nameof(MainViewModel.ResizeMaxHeight),
        nameof(MainViewModel.SelectedColorModeIndex)
    };

    private CancellationTokenSource? editorPreviewCancellation;
    private bool isUpdatingEditorPreview;
    private bool hasPendingEditorPreviewUpdate;
    private bool isSelectingCrop;
    private bool isCropSelectionMode;
    private bool isDraggingWatermark;
    private bool isSyncingResizeText;
    private int editorSourcePixelWidth;
    private int editorSourcePixelHeight;
    private Point cropSelectionStart;
    private Point watermarkDragStart;
    private double watermarkStartLeft;
    private double watermarkStartTop;

    public MainViewModel ViewModel { get; }

    public MainWindow(MainViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        try
        {
            SetWindowIcon();
        }
        catch (Exception ex)
        {
            App.LogException(ex);
        }
        EditorPreviewSurface.SizeChanged += (_, _) =>
        {
            UpdateEditorPreviewImageLayout();
            UpdateWatermarkAdornerPosition();
        };
        WatermarkAdorner.SizeChanged += (_, _) => UpdateWatermarkAdornerPosition();
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        Closed += MainWindow_Closed;
    }

    private async void AddFilesButton_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
        picker.FileTypeFilter.Add(".heic");
        picker.FileTypeFilter.Add(".heif");
        picker.FileTypeFilter.Add(".livp");

        var files = await picker.PickMultipleFilesAsync();
        await ViewModel.AddInputPathsAsync(files.Select(file => file.Path));
    }

    private async void AddFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker();
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
        picker.FileTypeFilter.Add("*");

        var folder = await picker.PickSingleFolderAsync();
        if (folder is not null)
        {
            await ViewModel.AddInputPathsAsync([folder.Path]);
        }
    }

    private async void SelectEditorImageButton_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
        picker.FileTypeFilter.Add(".jpg");
        picker.FileTypeFilter.Add(".jpeg");
        picker.FileTypeFilter.Add(".png");
        picker.FileTypeFilter.Add(".heic");
        picker.FileTypeFilter.Add(".heif");

        var file = await picker.PickSingleFileAsync();
        if (file is null)
        {
            return;
        }

        await ViewModel.LoadEditorImageAsync(file.Path);
        SetEditorSourcePixelSize(file.Path);
        await TrySetEditorPreviewImageAsync(file.Path, updateSourceDimensions: true);
        UpdateWatermarkAdornerPosition();
        QueueEditorPreviewUpdate();
    }

    private async void UpdateEditorPreviewButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var previewPath = await ViewModel.UpdateEditorPreviewAsync();
            await SetEditorPreviewImageAsync(previewPath, updateSourceDimensions: false);
        }
        catch (Exception ex)
        {
            await ShowEditorErrorDialogAsync(ex.Message);
        }
    }

    private async void SaveEditorImageButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.SaveEditorImageAsync();
            UpdateWatermarkAdornerPosition();
        }
        catch (Exception ex)
        {
            await ShowEditorErrorDialogAsync(ex.Message);
        }
    }

    private async void GenerateImageDescriptionButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.GenerateEditorImageDescriptionAsync();
            QueueEditorPreviewUpdate();
        }
        catch (Exception ex)
        {
            await ShowEditorErrorDialogAsync(ex.Message);
        }
    }

    private void EditorPreviewSurface_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!isCropSelectionMode || !ViewModel.CanEditImage || !TryGetImagePoint(e, out var imagePoint, out _))
        {
            return;
        }

        isSelectingCrop = true;
        cropSelectionStart = imagePoint;
        EditorPreviewSurface.CapturePointer(e.Pointer);
        UpdateCropSelectionRectangle(cropSelectionStart, cropSelectionStart);
    }

    private void EditorPreviewSurface_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!isSelectingCrop || !TryGetImagePoint(e, out var imagePoint, out _))
        {
            return;
        }

        UpdateCropSelectionRectangle(cropSelectionStart, imagePoint);
    }

    private void EditorPreviewSurface_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!isSelectingCrop)
        {
            return;
        }

        isSelectingCrop = false;
        isCropSelectionMode = false;
        EditorPreviewSurface.ReleasePointerCapture(e.Pointer);

        if (!TryGetImagePoint(e, out var imagePoint, out var imageBounds) || EditorPreviewImage.Source is not BitmapImage bitmapImage)
        {
            CropSelectionRectangle.Visibility = Visibility.Collapsed;
            return;
        }

        var sourceWidth = editorSourcePixelWidth > 0 ? editorSourcePixelWidth : bitmapImage.PixelWidth;
        var sourceHeight = editorSourcePixelHeight > 0 ? editorSourcePixelHeight : bitmapImage.PixelHeight;
        var selection = GetSelectionRect(cropSelectionStart, imagePoint);
        if (selection.Width < 8 || selection.Height < 8 || sourceWidth <= 0 || sourceHeight <= 0)
        {
            CropSelectionRectangle.Visibility = Visibility.Collapsed;
            return;
        }

        var cropX = (int)Math.Round((selection.X - imageBounds.X) * sourceWidth / imageBounds.Width);
        var cropY = (int)Math.Round((selection.Y - imageBounds.Y) * sourceHeight / imageBounds.Height);
        var cropWidth = (int)Math.Round(selection.Width * sourceWidth / imageBounds.Width);
        var cropHeight = (int)Math.Round(selection.Height * sourceHeight / imageBounds.Height);
        cropX = Math.Clamp(cropX, 0, Math.Max(0, sourceWidth - 1));
        cropY = Math.Clamp(cropY, 0, Math.Max(0, sourceHeight - 1));
        cropWidth = Math.Clamp(cropWidth, 1, sourceWidth - cropX);
        cropHeight = Math.Clamp(cropHeight, 1, sourceHeight - cropY);
        ViewModel.ApplyEditorCropSelection(cropX, cropY, cropWidth, cropHeight);
        CropSelectionRectangle.Visibility = Visibility.Collapsed;
    }

    private void StartCropSelectionButton_Click(object sender, RoutedEventArgs e)
    {
        if (!ViewModel.CanEditImage)
        {
            return;
        }

        isCropSelectionMode = true;
        ViewModel.BeginEditorCropSelection();
    }

    private void ClearCropSelectionButton_Click(object sender, RoutedEventArgs e)
    {
        isCropSelectionMode = false;
        ViewModel.ClearEditorCropSelection();
        CropSelectionRectangle.Visibility = Visibility.Collapsed;
        QueueEditorPreviewUpdate();
    }

    private void ToggleResizeOptionsButton_Click(object sender, RoutedEventArgs e)
    {
        ResizeOptionsPanel.Visibility = ResizeOptionsPanel.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void ResizeWidthTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (isSyncingResizeText || ResizeAspectRatioCheckBox.IsChecked != true || !TryGetEditorImageAspectRatio(out var aspectRatio))
        {
            return;
        }

        if (!int.TryParse(ResizeWidthTextBox.Text, out var width) || width <= 0)
        {
            return;
        }

        isSyncingResizeText = true;
        ResizeHeightTextBox.Text = Math.Max(1, (int)Math.Round(width / aspectRatio)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        isSyncingResizeText = false;
    }

    private void ResizeHeightTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (isSyncingResizeText || ResizeAspectRatioCheckBox.IsChecked != true || !TryGetEditorImageAspectRatio(out var aspectRatio))
        {
            return;
        }

        if (!int.TryParse(ResizeHeightTextBox.Text, out var height) || height <= 0)
        {
            return;
        }

        isSyncingResizeText = true;
        ResizeWidthTextBox.Text = Math.Max(1, (int)Math.Round(height * aspectRatio)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        isSyncingResizeText = false;
    }

    private void WatermarkAdorner_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!ViewModel.EnableWatermark || !ViewModel.CanEditImage || !TryGetRenderedImageBounds(out _))
        {
            return;
        }

        isDraggingWatermark = true;
        watermarkDragStart = e.GetCurrentPoint(EditorPreviewSurface).Position;
        watermarkStartLeft = Canvas.GetLeft(WatermarkAdorner);
        watermarkStartTop = Canvas.GetTop(WatermarkAdorner);
        WatermarkAdorner.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void WatermarkAdorner_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!isDraggingWatermark || !TryGetRenderedImageBounds(out var imageBounds))
        {
            return;
        }

        var currentPoint = e.GetCurrentPoint(EditorPreviewSurface).Position;
        var width = GetWatermarkAdornerWidth();
        var height = GetWatermarkAdornerHeight();
        var left = Math.Clamp(watermarkStartLeft + currentPoint.X - watermarkDragStart.X, imageBounds.X, imageBounds.X + imageBounds.Width - width);
        var top = Math.Clamp(watermarkStartTop + currentPoint.Y - watermarkDragStart.Y, imageBounds.Y, imageBounds.Y + imageBounds.Height - height);

        Canvas.SetLeft(WatermarkAdorner, left);
        Canvas.SetTop(WatermarkAdorner, top);
        ViewModel.WatermarkXRatio = Math.Clamp((left + width / 2 - imageBounds.X) / imageBounds.Width, 0, 1);
        ViewModel.WatermarkYRatio = Math.Clamp((top + height / 2 - imageBounds.Y) / imageBounds.Height, 0, 1);
        e.Handled = true;
    }

    private void WatermarkAdorner_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!isDraggingWatermark)
        {
            return;
        }

        isDraggingWatermark = false;
        WatermarkAdorner.ReleasePointerCapture(e.Pointer);
        e.Handled = true;
    }

    private async void SelectOutputFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker();
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
        picker.FileTypeFilter.Add("*");

        var folder = await picker.PickSingleFolderAsync();
        if (folder is not null)
        {
            ViewModel.OutputDirectory = folder.Path;
            ViewModel.AutoOutputDirectory = false;
        }
    }

    private async void StartButton_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.StartConversionAsync();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.CancelConversion();
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.Clear();
    }

    private async void OpenItemFolderButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string folderPath } || string.IsNullOrWhiteSpace(folderPath))
        {
            return;
        }

        if (Directory.Exists(folderPath))
        {
            await Launcher.LaunchFolderPathAsync(folderPath);
        }
    }

    private async void AddCloudSyncFoldersButton_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.AddKnownCloudSyncFoldersAsync();
    }

    private async void OpenIPhoneDeviceSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        await Launcher.LaunchUriAsync(new Uri("ms-settings:mobile-devices"));
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.EnableWatermark) or
            nameof(MainViewModel.WatermarkText) or
            nameof(MainViewModel.WatermarkXRatio) or
            nameof(MainViewModel.WatermarkYRatio) or
            nameof(MainViewModel.WatermarkAngle) or
            nameof(MainViewModel.WatermarkPreviewText))
        {
            UpdateWatermarkAdornerPosition();
        }

        if (e.PropertyName is null || !AutoPreviewPropertyNames.Contains(e.PropertyName))
        {
            return;
        }

        QueueEditorPreviewUpdate();
    }

    private void QueueEditorPreviewUpdate()
    {
        if (!ViewModel.CanEditImage)
        {
            return;
        }

        editorPreviewCancellation?.Cancel();
        editorPreviewCancellation?.Dispose();
        editorPreviewCancellation = new CancellationTokenSource();
        var cancellationToken = editorPreviewCancellation.Token;

        _ = UpdateEditorPreviewAfterDelayAsync(cancellationToken);
    }

    private async Task UpdateEditorPreviewAfterDelayAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(450, cancellationToken);

            if (isUpdatingEditorPreview || !ViewModel.CanEditImage)
            {
                hasPendingEditorPreviewUpdate = ViewModel.CanEditImage;
                return;
            }

            isUpdatingEditorPreview = true;
            var previewPath = await ViewModel.UpdateEditorPreviewAsync(cancellationToken);
            if (!cancellationToken.IsCancellationRequested)
            {
                await SetEditorPreviewImageAsync(previewPath, updateSourceDimensions: false);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ViewModel.ReportEditorPreviewError(ex.Message);
        }
        finally
        {
            isUpdatingEditorPreview = false;
            if (hasPendingEditorPreviewUpdate && ViewModel.CanEditImage)
            {
                hasPendingEditorPreviewUpdate = false;
                QueueEditorPreviewUpdate();
            }
        }
    }

    private void MainWindow_Closed(object sender, WindowEventArgs args)
    {
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        editorPreviewCancellation?.Cancel();
        editorPreviewCancellation?.Dispose();
    }

    private void BaiduMapApiKeyPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox passwordBox)
        {
            ViewModel.BaiduMapApiKey = passwordBox.Password;
        }
    }

    private void AiApiKeyPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox passwordBox)
        {
            ViewModel.AiApiKey = passwordBox.Password;
        }
    }

    private async void SubmitFeedbackButton_Click(object sender, RoutedEventArgs e)
    {
        var title = FeedbackTitleTextBox.Text;
        var body = string.IsNullOrWhiteSpace(FeedbackBodyTextBox.Text)
            ? "请在这里描述你的反馈、错误现象或功能建议。"
            : FeedbackBodyTextBox.Text;

        await FeedbackIssueService.OpenIssueAsync(title, body);
    }

    private void NavigationView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem selectedItem)
        {
            return;
        }

        var tag = selectedItem.Tag?.ToString();
        ConverterPage.Visibility = tag == "converter" ? Visibility.Visible : Visibility.Collapsed;
        EditorPage.Visibility = tag == "editor" ? Visibility.Visible : Visibility.Collapsed;
        GuidePage.Visibility = tag == "guide" ? Visibility.Visible : Visibility.Collapsed;
        AdvancedPage.Visibility = tag == "advanced" ? Visibility.Visible : Visibility.Collapsed;
        FeedbackPage.Visibility = tag == "feedback" ? Visibility.Visible : Visibility.Collapsed;
        ContactPage.Visibility = tag == "contact" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void GuideKeyboardAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        AppNavigation.SelectedItem = GuideNavigationItem;
        ConverterPage.Visibility = Visibility.Collapsed;
        EditorPage.Visibility = Visibility.Collapsed;
        GuidePage.Visibility = Visibility.Visible;
        AdvancedPage.Visibility = Visibility.Collapsed;
        FeedbackPage.Visibility = Visibility.Collapsed;
        ContactPage.Visibility = Visibility.Collapsed;
        args.Handled = true;
    }

    public async void ShowCrashFeedbackDialog(Exception exception)
    {
        var dialog = new ContentDialog
        {
            Title = "程序遇到错误",
            Content = "应用捕获到一个未处理错误。你可以把错误信息提交到 GitHub Issues，帮助定位问题。",
            PrimaryButtonText = "提交 Feedback",
            CloseButtonText = "关闭",
            XamlRoot = Content.XamlRoot
        };

        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary)
        {
            await FeedbackIssueService.OpenIssueAsync(
                "Apple Picture Tools crash report",
                FeedbackIssueService.BuildCrashIssueBody(exception));
        }
    }

    private void SetWindowIcon()
    {
        var windowHandle = WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(windowHandle);
        var appWindow = AppWindow.GetFromWindowId(windowId);
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        appWindow.SetIcon(iconPath);
    }

    private async Task SetEditorPreviewImageAsync(string imagePath, bool updateSourceDimensions)
    {
        var storageFile = await StorageFile.GetFileFromPathAsync(imagePath);
        using var stream = await storageFile.OpenAsync(FileAccessMode.Read);
        var bitmapImage = new BitmapImage();
        await bitmapImage.SetSourceAsync(stream);
        EditorPreviewImage.Source = bitmapImage;

        if (updateSourceDimensions || editorSourcePixelWidth <= 0 || editorSourcePixelHeight <= 0)
        {
            editorSourcePixelWidth = bitmapImage.PixelWidth;
            editorSourcePixelHeight = bitmapImage.PixelHeight;
        }

        UpdateEditorPreviewImageLayout();
        UpdateWatermarkAdornerPosition();
    }

    private async Task TrySetEditorPreviewImageAsync(string imagePath, bool updateSourceDimensions)
    {
        try
        {
            await SetEditorPreviewImageAsync(imagePath, updateSourceDimensions);
        }
        catch
        {
            UpdateEditorImageSizeText();
        }
    }

    private void SetEditorSourcePixelSize(string imagePath)
    {
        editorSourcePixelWidth = 0;
        editorSourcePixelHeight = 0;

        try
        {
            var imageInfo = new MagickImageInfo(imagePath);
            editorSourcePixelWidth = (int)imageInfo.Width;
            editorSourcePixelHeight = (int)imageInfo.Height;
        }
        catch
        {
        }

        UpdateEditorImageSizeText();
    }

    private bool TryGetImagePoint(PointerRoutedEventArgs e, out Point imagePoint, out Rect imageBounds)
    {
        imagePoint = default;
        imageBounds = default;

        if (!TryGetRenderedImageBounds(out imageBounds))
        {
            return false;
        }

        var pointerPoint = e.GetCurrentPoint(EditorPreviewSurface).Position;
        if (pointerPoint.X < imageBounds.X || pointerPoint.X > imageBounds.X + imageBounds.Width ||
            pointerPoint.Y < imageBounds.Y || pointerPoint.Y > imageBounds.Y + imageBounds.Height)
        {
            return false;
        }

        imagePoint = pointerPoint;
        return true;
    }

    private bool TryGetRenderedImageBounds(out Rect imageBounds)
    {
        imageBounds = default;

        if (EditorPreviewImage.Source is not BitmapImage { PixelWidth: > 0, PixelHeight: > 0 } bitmapImage)
        {
            return false;
        }

        var surfaceWidth = EditorPreviewSurface.ActualWidth;
        var surfaceHeight = EditorPreviewSurface.ActualHeight;
        if (surfaceWidth <= 0 || surfaceHeight <= 0)
        {
            return false;
        }

        var scale = Math.Min(1, Math.Min(surfaceWidth / bitmapImage.PixelWidth, surfaceHeight / bitmapImage.PixelHeight));
        var renderedWidth = bitmapImage.PixelWidth * scale;
        var renderedHeight = bitmapImage.PixelHeight * scale;
        imageBounds = new Rect(
            (surfaceWidth - renderedWidth) / 2,
            (surfaceHeight - renderedHeight) / 2,
            renderedWidth,
            renderedHeight);
        return true;
    }

    private void UpdateEditorPreviewImageLayout()
    {
        if (!TryGetRenderedImageBounds(out var imageBounds))
        {
            UpdateEditorImageSizeText();
            return;
        }

        EditorPreviewImage.Width = imageBounds.Width;
        EditorPreviewImage.Height = imageBounds.Height;
        UpdateEditorImageSizeText();
    }

    private void UpdateEditorImageSizeText()
    {
        if (editorSourcePixelWidth > 0 && editorSourcePixelHeight > 0)
        {
            EditorImageSizeTextBlock.Text = $"当前照片：{editorSourcePixelWidth} x {editorSourcePixelHeight} px";
            return;
        }

        if (EditorPreviewImage.Source is BitmapImage { PixelWidth: > 0, PixelHeight: > 0 } bitmapImage)
        {
            EditorImageSizeTextBlock.Text = $"当前照片：{bitmapImage.PixelWidth} x {bitmapImage.PixelHeight} px";
            return;
        }

        EditorImageSizeTextBlock.Text = "当前照片：-- x -- px";
    }

    private void UpdateWatermarkAdornerPosition()
    {
        if (!ViewModel.EnableWatermark || !ViewModel.CanEditImage || !TryGetRenderedImageBounds(out var imageBounds))
        {
            WatermarkAdorner.Visibility = Visibility.Collapsed;
            return;
        }

        var width = GetWatermarkAdornerWidth();
        var height = GetWatermarkAdornerHeight();
        var left = imageBounds.X + imageBounds.Width * ViewModel.WatermarkXRatio - width / 2;
        var top = imageBounds.Y + imageBounds.Height * ViewModel.WatermarkYRatio - height / 2;
        Canvas.SetLeft(WatermarkAdorner, Math.Clamp(left, imageBounds.X, imageBounds.X + imageBounds.Width - width));
        Canvas.SetTop(WatermarkAdorner, Math.Clamp(top, imageBounds.Y, imageBounds.Y + imageBounds.Height - height));
        WatermarkAdorner.Visibility = Visibility.Visible;
    }

    private double GetWatermarkAdornerWidth()
        => WatermarkAdorner.ActualWidth > 0 ? WatermarkAdorner.ActualWidth : Math.Max(96, ViewModel.WatermarkPreviewText.Length * 24 + 28);

    private double GetWatermarkAdornerHeight()
        => WatermarkAdorner.ActualHeight > 0 ? WatermarkAdorner.ActualHeight : 44;

    private void UpdateCropSelectionRectangle(Point start, Point end)
    {
        var selection = GetSelectionRect(start, end);
        Canvas.SetLeft(CropSelectionRectangle, selection.X);
        Canvas.SetTop(CropSelectionRectangle, selection.Y);
        CropSelectionRectangle.Width = selection.Width;
        CropSelectionRectangle.Height = selection.Height;
        CropSelectionRectangle.Visibility = Visibility.Visible;
    }

    private static Rect GetSelectionRect(Point start, Point end)
    {
        var x = Math.Min(start.X, end.X);
        var y = Math.Min(start.Y, end.Y);
        return new Rect(x, y, Math.Abs(start.X - end.X), Math.Abs(start.Y - end.Y));
    }

    private bool TryGetEditorImageAspectRatio(out double aspectRatio)
    {
        aspectRatio = 0;
        if (EditorPreviewImage.Source is not BitmapImage { PixelWidth: > 0, PixelHeight: > 0 } bitmapImage)
        {
            return false;
        }

        aspectRatio = bitmapImage.PixelWidth / (double)bitmapImage.PixelHeight;
        return true;
    }

    private async Task ShowEditorErrorDialogAsync(string message)
    {
        var dialog = new ContentDialog
        {
            Title = "编辑失败",
            Content = message,
            CloseButtonText = "关闭",
            XamlRoot = Content.XamlRoot
        };

        await dialog.ShowAsync();
    }
}