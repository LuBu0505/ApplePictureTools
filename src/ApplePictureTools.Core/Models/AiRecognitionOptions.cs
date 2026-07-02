namespace ApplePictureTools.Core.Models;

public sealed class AiRecognitionOptions
{
    public bool EnableRecognition { get; init; }
    public string? ProviderName { get; init; }
    public string? Endpoint { get; init; }
    public string? ApiKey { get; init; }
    public string Model { get; init; } = "gpt-4o-mini";
    public string Prompt { get; init; } = "请用一句简短中文描述这张照片的主要内容。";
}