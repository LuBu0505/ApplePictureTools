namespace ApplePictureTools.Core.Models;

public sealed class ImageEditOptions
{
    public int RotationDegrees { get; init; }
    public int MaxWidth { get; init; }
    public int MaxHeight { get; init; }
    public bool EnableCrop { get; init; }
    public int CropX { get; init; }
    public int CropY { get; init; }
    public int CropWidth { get; init; }
    public int CropHeight { get; init; }
    public ImageColorMode ColorMode { get; init; } = ImageColorMode.Original;
    public int Brightness { get; init; }
    public int Contrast { get; init; }
    public int Saturation { get; init; }
    public string? WatermarkText { get; init; }
    public int WatermarkFontSize { get; init; }
    public double WatermarkXRatio { get; init; } = 0.78;
    public double WatermarkYRatio { get; init; } = 0.82;
    public double WatermarkAngle { get; init; }
    public bool EnableMetadataOverlay { get; init; }
    public MetadataDisplayMode MetadataDisplayMode { get; init; } = MetadataDisplayMode.TransparentOverlay;
    public double MetadataOverlayOpacity { get; init; } = 0.58;
    public int MetadataFontSize { get; init; } = 30;
    public int MetadataExtensionHeight { get; init; } = 180;
    public string? MetadataOverlayText { get; init; }
}