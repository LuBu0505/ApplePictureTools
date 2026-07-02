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

namespace ApplePictureTools.App;

public partial class App : Application
{
    private readonly ServiceProvider services;
    private Window? window;

    public App()
    {
        InitializeComponent();
        UnhandledException += App_UnhandledException;
        services = ConfigureServices();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        window = services.GetRequiredService<MainWindow>();
        window.Activate();
    }

    private void App_UnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        e.Handled = true;

        if (window is MainWindow mainWindow)
        {
            mainWindow.ShowCrashFeedbackDialog(e.Exception);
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