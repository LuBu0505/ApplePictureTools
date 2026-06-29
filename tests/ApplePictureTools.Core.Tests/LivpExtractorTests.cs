using System.IO.Compression;
using ApplePictureTools.Infrastructure.Livp;

namespace ApplePictureTools.Core.Tests;

public sealed class LivpExtractorTests
{
    [Fact]
    public async Task ExtractAsync_ReturnsImageAndVideoPaths_WhenLivpContainsBoth()
    {
        using var temp = new TemporaryDirectory();
        var livpPath = Path.Combine(temp.Path, "IMG_0001.livp");
        CreateLivp(livpPath, includeImage: true, includeVideo: true);

        var workingDirectory = Path.Combine(temp.Path, "work");
        var extractor = new LivpExtractor();

        var result = await extractor.ExtractAsync(livpPath, workingDirectory, CancellationToken.None);

        Assert.NotNull(result.ImagePath);
        Assert.NotNull(result.VideoPath);
        Assert.True(File.Exists(result.ImagePath));
        Assert.True(File.Exists(result.VideoPath));
    }

    private static void CreateLivp(string livpPath, bool includeImage, bool includeVideo)
    {
        using var archive = ZipFile.Open(livpPath, ZipArchiveMode.Create);

        if (includeImage)
        {
            var imageEntry = archive.CreateEntry("IMG_0001.jpg");
            using var imageStream = imageEntry.Open();
            imageStream.Write(TestImages.OnePixelJpeg);
        }

        if (includeVideo)
        {
            var videoEntry = archive.CreateEntry("IMG_0001.mov");
            using var videoStream = videoEntry.Open();
            videoStream.Write([1, 2, 3, 4]);
        }
    }
}