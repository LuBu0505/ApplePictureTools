using ApplePictureTools.Core.Models;

namespace ApplePictureTools.Core.Abstractions;

public interface IOutputPathService
{
    string GetOutputDirectory(string sourcePath, ConversionOptions options);

    string GetAvailableFilePath(string outputDirectory, string baseFileName, string extension);
}