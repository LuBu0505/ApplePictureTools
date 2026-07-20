using ApplePictureTools.App.ViewModels;
using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Infrastructure.Ai;
using ApplePictureTools.Infrastructure.Conversion;
using ApplePictureTools.Infrastructure.Detection;
using ApplePictureTools.Infrastructure.FileSystem;
using ApplePictureTools.Infrastructure.Imaging;
using ApplePictureTools.Infrastructure.Location;
using ApplePictureTools.Infrastructure.Livp;
using ApplePictureTools.Infrastructure.Video;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using System.Text;

namespace ApplePictureTools.App;

public partial class App : Application
{
    private readonly ServiceProvider services;
    private Window? window;

    public App()
    {
        AppDomain.CurrentDomain.UnhandledException += AppDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
        InitializeComponent();
        UnhandledException += App_UnhandledException;
        services = ConfigureServices();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            window = services.GetRequiredService<MainWindow>();
            window.Activate();
        }
        catch (Exception ex)
        {
            LogException(ex);
            throw;
        }
    }

    private void App_UnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        LogException(e.Exception);
        e.Handled = true;

        if (window is MainWindow mainWindow)
        {
            mainWindow.ShowCrashFeedbackDialog(e.Exception);
        }
    }

    private static void AppDomain_UnhandledException(object sender, System.UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            LogException(exception);
        }
    }

    private static void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        LogException(e.Exception);
        e.SetObserved();
    }

    public static void LogException(Exception exception)
    {
        try
        {
            var logDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ApplePictureTools");
            Directory.CreateDirectory(logDirectory);

            var builder = new StringBuilder()
                .AppendLine($"[{DateTimeOffset.Now:O}]")
                .AppendLine(exception.ToString())
                .AppendLine();

            File.AppendAllText(Path.Combine(logDirectory, "crash.log"), builder.ToString());
        }
        catch
        {
            // Logging must never become another launch failure.
        }
    }

    private static ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IFileScanner, FileScanner>();
        services.AddSingleton<IFormatDetector, FormatDetector>();
        services.AddSingleton<IImageConverter, ImageConverter>();
        services.AddSingleton<IPhotoMetadataReader, PhotoMetadataReader>();
        services.AddSingleton<ILocationResolver, BaiduLocationResolver>();
        services.AddSingleton<IImageContentRecognizer, OpenAiCompatibleImageContentRecognizer>();
        services.AddSingleton<ILivpExtractor, LivpExtractor>();
        services.AddSingleton<IVideoProcessor, VideoProcessor>();
        services.AddSingleton<IOutputPathService, OutputPathService>();
        services.AddTransient<IConversionOrchestrator, ConversionOrchestrator>();
        services.AddTransient<MainViewModel>();
        services.AddTransient<MainWindow>();

        return services.BuildServiceProvider();
    }
}