using ApplePictureTools.App.Services;
using ApplePictureTools.App.ViewModels;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using Windows.Storage.Pickers;
using Windows.System;
using WinRT.Interop;

namespace ApplePictureTools.App;

public sealed partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; }

    public MainWindow(MainViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        SetWindowIcon();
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
        GuidePage.Visibility = tag == "guide" ? Visibility.Visible : Visibility.Collapsed;
        AdvancedPage.Visibility = tag == "advanced" ? Visibility.Visible : Visibility.Collapsed;
        FeedbackPage.Visibility = tag == "feedback" ? Visibility.Visible : Visibility.Collapsed;
        ContactPage.Visibility = tag == "contact" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void GuideKeyboardAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        AppNavigation.SelectedItem = GuideNavigationItem;
        ConverterPage.Visibility = Visibility.Collapsed;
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
}