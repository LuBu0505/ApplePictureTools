namespace ApplePictureTools.Core.Models;

public sealed record ConversionProgress(
    Guid ItemId,
    ConversionStatus Status,
    MediaFileType FileType,
    IReadOnlyList<string> OutputPaths,
    string? ErrorMessage,
    string? WarningMessage);