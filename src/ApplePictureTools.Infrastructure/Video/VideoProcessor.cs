using ApplePictureTools.Core.Abstractions;
using ApplePictureTools.Core.Models;
using System.Diagnostics;

namespace ApplePictureTools.Infrastructure.Video;

public sealed class VideoProcessor : IVideoProcessor
{
    public async Task<string> CopyVideoAsync(
        string sourcePath,
        string outputPath,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);

        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        await using var source = File.OpenRead(sourcePath);
        await using var destination = File.Create(outputPath);
        await source.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);

        return outputPath;
    }

    public async Task<string> ConvertToMp4Async(
        string sourcePath,
        string outputPath,
        VideoTranscodeOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        ArgumentNullException.ThrowIfNull(options);

        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        var videoArguments = options.RemuxOnly
            ? "-c copy"
            : $"-c:v libx264 -preset {EscapeArgument(options.Preset)} -crf {options.Crf} -c:a {EscapeArgument(options.AudioCodec)}";

        var startInfo = new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = $"-y -i {EscapeArgument(sourcePath)} {videoArguments} {EscapeArgument(outputPath)}",
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = startInfo };

        try
        {
            process.Start();
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            throw new InvalidOperationException("未找到 FFmpeg。请先安装 FFmpeg 并添加到 PATH 后再启用 MOV 转 MP4。", ex);
        }

        var standardOutputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var standardErrorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        await standardOutputTask.ConfigureAwait(false);
        var standardError = await standardErrorTask.ConfigureAwait(false);

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"FFmpeg 转 MP4 失败：{standardError.Trim()}");
        }

        return outputPath;
    }

    private static string EscapeArgument(string value)
        => $"\"{value.Replace("\"", "\\\"")}\"";
}