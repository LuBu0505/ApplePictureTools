namespace ApplePictureTools.Core.Models;

public sealed class VideoTranscodeOptions
{
    public string Preset { get; init; } = "medium";
    public int Crf { get; init; } = 20;
    public string AudioCodec { get; init; } = "aac";
    public bool RemuxOnly { get; init; }
}