using ApplePictureTools.Infrastructure.FileSystem;

namespace ApplePictureTools.Core.Tests;

public sealed class FileScannerTests
{
    [Fact]
    public async Task ScanFilesAsync_ReturnsSupportedFilesOnly()
    {
        using var temp = new TemporaryDirectory();
        var heic = temp.CreateFile("IMG_0001.HEIC");
        var livp = temp.CreateFile("IMG_0002.livp");
        temp.CreateFile("notes.txt");

        var scanner = new FileScanner();

        var files = await scanner.ScanFilesAsync([temp.Path], recursive: false, CancellationToken.None);

        Assert.Contains(Path.GetFullPath(heic), files);
        Assert.Contains(Path.GetFullPath(livp), files);
        Assert.DoesNotContain(files, path => path.EndsWith("notes.txt", StringComparison.OrdinalIgnoreCase));
    }
}