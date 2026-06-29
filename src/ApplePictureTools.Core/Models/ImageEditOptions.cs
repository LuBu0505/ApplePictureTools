namespace ApplePictureTools.Core.Models;

public sealed class ImageEditOptions
{
    public int RotationDegrees { get; init; }
    public int MaxWidth { get; init; }
    public int MaxHeight { get; init; }
    public string? WatermarkText { get; init; }
    public int WatermarkFontSize { get; init; } = 28;
}