namespace ApplePictureTools.Core.Models;

public sealed class ConversionOptions
{
    public string? OutputDirectory { get; init; }
    public bool UseSourceSiblingConvertedFolder { get; init; } = true;
    public bool PreserveDirectoryStructure { get; init; }
    public ImageOutputFormat ImageOutputFormat { get; init; } = ImageOutputFormat.Jpeg;
    public ImageEditOptions ImageEdits { get; init; } = new();
    public BaiduMapOptions BaiduMap { get; init; } = new();
    public AiRecognitionOptions AiRecognition { get; init; } = new();
    public int JpegQuality { get; init; } = 90;
    public bool ConvertMovToMp4 { get; init; }
    public VideoTranscodeOptions VideoTranscode { get; init; } = new();
    public LivePhotoOutputMode LivePhotoOutputMode { get; init; } = LivePhotoOutputMode.ExtractImageAndVideo;
    public bool EnableCloudSyncImport { get; init; }
    public bool EnableIPhoneDirectImport { get; init; }
    public int MaxConcurrency { get; init; } = 2;
}