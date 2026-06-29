using System.IO.Compression;
using ApplePictureTools.Core.Models;
using ApplePictureTools.Infrastructure.Detection;

namespace ApplePictureTools.Core.Tests;

public sealed class FormatDetectorTests
{
    [Fact]
    public async Task DetectAsync_ReturnsHeic_ForHeicExtension()
    {
        using var temp = new TemporaryDirectory();
        var filePath = temp.CreateFile("IMG_0001.heic", CreateHeifHeader("heic"));
        var detector = new FormatDetector();

        var result = await detector.DetectAsync(filePath, CancellationToken.None);

        Assert.Equal(MediaFileType.Heic, result);
    }

    [Fact]
    public async Task DetectAsync_ReturnsUnsupported_ForInvalidHeicContent()
    {
        using var temp = new TemporaryDirectory();
        var filePath = temp.CreateFile("IMG_0001.heic", [1, 2, 3, 4]);
        var detector = new FormatDetector();

        var result = await detector.DetectAsync(filePath, CancellationToken.None);

        Assert.Equal(MediaFileType.Unsupported, result);
    }

    [Fact]
    public async Task DetectAsync_ReturnsLivp_ForReadableZipLivp()
    {
        using var temp = new TemporaryDirectory();
        var filePath = Path.Combine(temp.Path, "IMG_0002.livp");

        using (var archive = ZipFile.Open(filePath, ZipArchiveMode.Create))
        {
            archive.CreateEntry("IMG_0002.heic");
        }

        var detector = new FormatDetector();

        var result = await detector.DetectAsync(filePath, CancellationToken.None);

        Assert.Equal(MediaFileType.Livp, result);
    }

    private static byte[] CreateHeifHeader(string brand)
    {
        var bytes = new byte[24];
        bytes[3] = 24;
        bytes[4] = (byte)'f';
        bytes[5] = (byte)'t';
        bytes[6] = (byte)'y';
        bytes[7] = (byte)'p';

        for (var index = 0; index < brand.Length; index++)
        {
            bytes[8 + index] = (byte)brand[index];
        }

        return bytes;
    }
}