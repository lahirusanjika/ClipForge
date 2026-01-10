using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ClipForge.Core;

public static class ToolManager
{
    private const long MinYtDlpBytes = 1_000_000;
    private const long MinFfmpegBytes = 1_000_000;
    private const long MinAria2Bytes = 200_000;
    private static readonly TimeSpan YtDlpMaxAge = TimeSpan.FromDays(7);
    private static readonly TimeSpan FfmpegMaxAge = TimeSpan.FromDays(30);
    private static readonly TimeSpan Aria2MaxAge = TimeSpan.FromDays(90);
    private static readonly SemaphoreSlim YtDlpLock = new(1, 1);
    private static readonly SemaphoreSlim FfmpegLock = new(1, 1);
    private static readonly SemaphoreSlim Aria2Lock = new(1, 1);
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10) };

    private static string LocalToolsDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ClipForge",
        "Tools");

    public static Task<string> GetYtDlpPathAsync(CancellationToken token)
        => EnsureToolAsync(
            "yt-dlp.exe",
            Path.Combine(AppContext.BaseDirectory, "Tools", "yt-dlp.exe"),
            YtDlpMaxAge,
            MinYtDlpBytes,
            DownloadYtDlpAsync,
            YtDlpLock,
            token);

    public static Task<string> GetFfmpegPathAsync(CancellationToken token)
        => EnsureToolAsync(
            "ffmpeg.exe",
            Path.Combine(AppContext.BaseDirectory, "Tools", "ffmpeg.exe"),
            FfmpegMaxAge,
            MinFfmpegBytes,
            DownloadFfmpegAsync,
            FfmpegLock,
            token);

    public static Task<string> GetAria2PathAsync(CancellationToken token)
        => EnsureToolAsync(
            "aria2c.exe",
            Path.Combine(AppContext.BaseDirectory, "Tools", "aria2c.exe"),
            Aria2MaxAge,
            MinAria2Bytes,
            DownloadAria2Async,
            Aria2Lock,
            token);

    private static async Task<string> EnsureToolAsync(
        string fileName,
        string bundledPath,
        TimeSpan maxAge,
        long minBytes,
        Func<string, CancellationToken, Task<bool>> downloader,
        SemaphoreSlim gate,
        CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var localPath = Path.Combine(LocalToolsDir, fileName);
            if (IsValidTool(localPath, minBytes))
            {
                if (!IsStale(localPath, maxAge))
                {
                    return localPath;
                }

                if (await downloader(localPath, token))
                {
                    return localPath;
                }

                return localPath;
            }

            if (IsValidTool(bundledPath, minBytes))
            {
                Directory.CreateDirectory(LocalToolsDir);
                File.Copy(bundledPath, localPath, true);
                if (IsValidTool(localPath, minBytes))
                {
                    return localPath;
                }
            }

            if (await downloader(localPath, token))
            {
                return localPath;
            }

            throw new FileNotFoundException($"{fileName} not available.", localPath);
        }
        finally
        {
            gate.Release();
        }
    }

    private static bool IsValidTool(string path, long minBytes)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            return new FileInfo(path).Length >= minBytes;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsStale(string path, TimeSpan maxAge)
    {
        if (maxAge <= TimeSpan.Zero)
        {
            return false;
        }

        try
        {
            var age = DateTime.UtcNow - File.GetLastWriteTimeUtc(path);
            return age > maxAge;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<bool> DownloadYtDlpAsync(string targetPath, CancellationToken token)
    {
        var tempPath = targetPath + ".tmp";
        try
        {
            Directory.CreateDirectory(LocalToolsDir);
            using var response = await Http.GetAsync(
                "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe",
                HttpCompletionOption.ResponseHeadersRead,
                token);
            response.EnsureSuccessStatusCode();

            await using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await response.Content.CopyToAsync(fs, token);
            }

            if (!IsValidTool(tempPath, MinYtDlpBytes))
            {
                TryDelete(tempPath);
                return false;
            }

            File.Move(tempPath, targetPath, true);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Log($"yt-dlp download failed: {ex.Message}");
            TryDelete(tempPath);
            return false;
        }
    }

    private static async Task<bool> DownloadFfmpegAsync(string targetPath, CancellationToken token)
    {
        var zipPath = Path.Combine(Path.GetTempPath(), "clipforge-ffmpeg.zip");
        var tempExePath = targetPath + ".tmp";
        try
        {
            Directory.CreateDirectory(LocalToolsDir);
            using var response = await Http.GetAsync(
                "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip",
                HttpCompletionOption.ResponseHeadersRead,
                token);
            response.EnsureSuccessStatusCode();

            await using (var fs = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await response.Content.CopyToAsync(fs, token);
            }

            using var archive = ZipFile.OpenRead(zipPath);
            var entry = archive.Entries.FirstOrDefault(e =>
                e.FullName.EndsWith("/bin/ffmpeg.exe", StringComparison.OrdinalIgnoreCase) ||
                e.FullName.EndsWith("\\bin\\ffmpeg.exe", StringComparison.OrdinalIgnoreCase));

            if (entry == null)
            {
                Logger.Log("ffmpeg download failed: ffmpeg.exe not found in archive.");
                return false;
            }

            entry.ExtractToFile(tempExePath, true);
            if (!IsValidTool(tempExePath, MinFfmpegBytes))
            {
                TryDelete(tempExePath);
                return false;
            }

            File.Move(tempExePath, targetPath, true);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Log($"ffmpeg download failed: {ex.Message}");
            TryDelete(tempExePath);
            return false;
        }
        finally
        {
            TryDelete(zipPath);
        }
    }

    private static async Task<bool> DownloadAria2Async(string targetPath, CancellationToken token)
    {
        var zipPath = Path.Combine(Path.GetTempPath(), "clipforge-aria2.zip");
        var tempExePath = targetPath + ".tmp";
        try
        {
            Directory.CreateDirectory(LocalToolsDir);
            using var response = await Http.GetAsync(
                "https://github.com/aria2/aria2/releases/download/release-1.37.0/aria2-1.37.0-win-64bit-build1.zip",
                HttpCompletionOption.ResponseHeadersRead,
                token);
            response.EnsureSuccessStatusCode();

            await using (var fs = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await response.Content.CopyToAsync(fs, token);
            }

            using var archive = ZipFile.OpenRead(zipPath);
            var entry = archive.Entries.FirstOrDefault(e =>
                e.Name.Equals("aria2c.exe", StringComparison.OrdinalIgnoreCase));

            if (entry == null)
            {
                Logger.Log("aria2c download failed: aria2c.exe not found in archive.");
                return false;
            }

            entry.ExtractToFile(tempExePath, true);
            if (!IsValidTool(tempExePath, MinAria2Bytes))
            {
                TryDelete(tempExePath);
                return false;
            }

            File.Move(tempExePath, targetPath, true);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Log($"aria2c download failed: {ex.Message}");
            TryDelete(tempExePath);
            return false;
        }
        finally
        {
            TryDelete(zipPath);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
        }
    }
}
