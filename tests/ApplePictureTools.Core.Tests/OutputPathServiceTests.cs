using ApplePictureTools.Core.Models;
using ApplePictureTools.Infrastructure.FileSystem;

namespace ApplePictureTools.Core.Tests;

public sealed class OutputPathServiceTests
{
    [Fact]
    public void GetOutputDirectory_UsesConvertedFolderBesideSourceByDefault()
    {
        using var temp = new TemporaryDirectory();
        var sourcePath = temp.CreateFile("IMG_0001.heic");
        var service = new OutputPathService();

        var outputDirectory = service.GetOutputDirectory(sourcePath, new ConversionOptions());

        Assert.Equal(Path.Combine(temp.Path, "Converted"), outputDirectory);
    }

    [Fact]
    public void GetAvailableFilePath_AppendsNumber_WhenFileExists()
    {
        using var temp = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(temp.Path, "IMG_0001.jpg"), string.Empty);
        var service = new OutputPathService();

        var outputPath = service.GetAvailableFilePath(temp.Path, "IMG_0001", ".jpg");

        Assert.Equal(Path.Combine(temp.Path, "IMG_0001_1.jpg"), outputPath);
    }
}