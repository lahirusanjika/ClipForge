using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ClipForge.Core;

namespace ClipForge.Services;

public static class MetadataService
{
    public static async Task<(string title, string thumb)> Fetch(
        string url,
        string cookiesPath = null,
        string cookiesBrowserId = null)
    {
        var toolPath = await ToolManager.GetYtDlpPathAsync(CancellationToken.None);
        var cookiesArg = CookieHelper.BuildCookiesArg(cookiesPath, cookiesBrowserId);

        var psi = new ProcessStartInfo
        {
            FileName = toolPath,
            Arguments = $"{cookiesArg} --skip-download --no-playlist --dump-single-json --no-warnings --no-color {url}".Trim(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var p = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start yt-dlp.");
        var outputTask = p.StandardOutput.ReadToEndAsync();
        var errorTask = p.StandardError.ReadToEndAsync();
        await Task.WhenAll(outputTask, errorTask, p.WaitForExitAsync());

        if (p.ExitCode != 0)
        {
            var err = errorTask.Result.Trim();
            throw new Exception(string.IsNullOrWhiteSpace(err) ? "Metadata fetch failed." : err);
        }

        var json = outputTask.Result;
        var line = json.Split('\n').FirstOrDefault(l => l.TrimStart().StartsWith("{"));
        if (string.IsNullOrWhiteSpace(line))
        {
            return (null, null);
        }

        using var doc = JsonDocument.Parse(line);
        var t = doc.RootElement.TryGetProperty("title", out var title) ? title.GetString() : null;
        var th = doc.RootElement.TryGetProperty("thumbnail", out var thumb) ? thumb.GetString() : null;
        return (t, th);
    }

}
