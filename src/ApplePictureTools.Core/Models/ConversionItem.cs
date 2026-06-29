namespace ApplePictureTools.Core.Models;

public sealed class ConversionItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string SourcePath { get; init; }
    public string FileName => Path.GetFileName(SourcePath);
    public MediaFileType FileType { get; set; } = MediaFileType.Unknown;
    public ConversionStatus Status { get; set; } = ConversionStatus.Waiting;
    public List<string> OutputPaths { get; } = [];
    public string? ErrorMessage { get; set; }
    public string? WarningMessage { get; set; }
}