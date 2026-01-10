using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ClipForge.Core;

namespace ClipForge.Services;

public static class EngineRunner
{
    private static readonly Regex TemplateRx = new(@"PROGRESS:\s*(?<pct>[^|]+)\|DOWN:(?<down>[^|]+)\|TOTAL:(?<total>[^|]+)\|EST:(?<est>[^|]+)\|SPEED:\s*(?<speed>[^|]+)",
        RegexOptions.Compiled);
    private static readonly Regex ProgressRx = new(@"\b(?<pct>\d{1,3}(?:\.\d+)?)%\b", RegexOptions.Compiled);
    private static readonly Regex SpeedValueRx = new(@"(?<val>\d+(?:\.\d+)?)\s*(?<unit>B|[KMGT]i?B)/s",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex AriaProgressRx = new(@"\((?<pct>\d{1,3}(?:\.\d+)?)%\).*?DL:(?<speed>\d+(?:\.\d+)?)(?<unit>KiB|MiB|GiB|KB|MB|GB|B)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static async Task Run(Job job, CancellationToken token)
    {
        var outDir = FolderResolver.Resolve(job.Platform);
        Directory.CreateDirectory(outDir);

        var toolPath = await ToolManager.GetYtDlpPathAsync(token);
        var cookiesArg = CookieHelper.BuildCookiesArg(job.CookiesPath, job.CookiesBrowserId);
        string ffmpegPath = null;
        try
        {
            ffmpegPath = await ToolManager.GetFfmpegPathAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            Logger.Log($"ffmpeg unavailable, using fallback format: {ex.Message}");
        }

        var hasFfmpeg = !string.IsNullOrWhiteSpace(ffmpegPath);
        if (job.Preset == Preset.Mp3 && !hasFfmpeg)
        {
            throw new Exception("ffmpeg is required for MP3 downloads.");
        }

        var ffmpegArg = hasFfmpeg ? $" --ffmpeg-location \"{ffmpegPath}\"" : string.Empty;

        string aria2cPath = null;
        try
        {
            aria2cPath = await ToolManager.GetAria2PathAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            Logger.Log($"aria2c unavailable: {ex.Message}");
        }

        var downloaderArg = string.Empty;
        if (!string.IsNullOrWhiteSpace(aria2cPath))
        {
            var ariaArgs = job.FastMode
                ? "-x 16 -s 16 -k 2M --file-allocation=none"
                : job.Preset switch
                {
                    Preset.Turbo => "-x 16 -s 16 -k 2M --file-allocation=none",
                    Preset.Bulk => "-x 8 -s 8 -k 1M --file-allocation=none",
                    _ => "-x 8 -s 8 -k 1M --file-allocation=none"
                };
            downloaderArg = $" --downloader aria2c --downloader-args \"aria2c:{ariaArgs}\"";
            Logger.Log($"Using aria2c for {job.Preset}: {ariaArgs}");
        }

        var outputTemplate = Path.Combine(outDir, "%(title)s.%(ext)s");

        async Task RunOnceAsync(string cookiesArgOverride)
        {
            var args = PresetArgs.Build(job.Preset, hasFfmpeg, job.FastMode)
                + ffmpegArg
                + cookiesArgOverride
                + downloaderArg
                + $" -o \"{outputTemplate}\" "
                + "--retries 8 --fragment-retries 8 "
                + job.Url;

            var psi = new ProcessStartInfo
            {
                FileName = toolPath,
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var p = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start yt-dlp.");
            var errors = new StringBuilder();

            void HandleOutput(string data)
            {
                var line = data?.Trim();
                if (string.IsNullOrWhiteSpace(line))
                {
                    return;
                }

            if (TryUpdateFromTemplate(line, job))
            {
                return;
            }

            if (TryUpdateFromAria(line, job))
            {
                return;
            }

            var progressMatch = ProgressRx.Match(line);
            if (progressMatch.Success
                && double.TryParse(progressMatch.Groups["pct"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var pct))
            {
                    job.Progress = pct;
                }

                UpdateSpeedFromString(job, line);
            }

            p.OutputDataReceived += (_, e) => HandleOutput(e.Data);
            p.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    errors.AppendLine(e.Data);
                }
                HandleOutput(e.Data);
            };

            p.BeginOutputReadLine();
            p.BeginErrorReadLine();

            using var reg = token.Register(() =>
            {
                try
                {
                    if (!p.HasExited)
                    {
                        p.Kill(true);
                    }
                }
                catch
                {
                }
            });

            await p.WaitForExitAsync(token);
            if (p.ExitCode != 0)
            {
                var err = errors.ToString().Trim();
                throw new Exception(string.IsNullOrWhiteSpace(err) ? "yt-dlp failed" : err);
            }
        }

        try
        {
            await RunOnceAsync(cookiesArg);
        }
        catch (Exception ex) when (!string.IsNullOrWhiteSpace(cookiesArg) && CookieHelper.IsCookieError(ex.Message))
        {
            Logger.Log("Browser cookies failed. Retrying without cookies.");
            await RunOnceAsync(string.Empty);
        }
    }

    private static string FormatSpeed(double value, string unitRaw)
    {
        var unit = unitRaw.ToUpperInvariant();
        var mb = unit switch
        {
            "B" => value / 1024d / 1024d,
            "KB" or "KIB" => value / 1024d,
            "GB" or "GIB" => value * 1024d,
            "MB" or "MIB" => value,
            _ => value
        };
        return mb.ToString("0.0", CultureInfo.InvariantCulture) + " MB/s";
    }

    private static bool TryUpdateFromTemplate(string data, Job job)
    {
        var match = TemplateRx.Match(data);
        if (!match.Success)
        {
            return false;
        }

        var pctText = match.Groups["pct"].Value;
        if (!TryUpdatePercentFromText(job, pctText))
        {
            if (TryParseBytes(match.Groups["down"].Value, out var downBytes))
            {
                if (TryParseBytes(match.Groups["total"].Value, out var totalBytes) && totalBytes > 0)
                {
                    job.Progress = downBytes * 100d / totalBytes;
                }
                else if (TryParseBytes(match.Groups["est"].Value, out var estBytes) && estBytes > 0)
                {
                    job.Progress = downBytes * 100d / estBytes;
                }
            }
        }

        UpdateSpeedFromString(job, match.Groups["speed"].Value);
        return true;
    }

    private static void UpdateSpeedFromString(Job job, string speedText)
    {
        if (string.IsNullOrWhiteSpace(speedText))
        {
            return;
        }

        if (speedText.Equals("Unknown", StringComparison.OrdinalIgnoreCase)
            || speedText.Equals("NA", StringComparison.OrdinalIgnoreCase)
            || speedText.Equals("N/A", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var match = SpeedValueRx.Match(speedText);
        if (match.Success
            && double.TryParse(match.Groups["val"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var val))
        {
            job.Speed = FormatSpeed(val, match.Groups["unit"].Value);
        }
    }

    private static bool TryUpdateFromAria(string data, Job job)
    {
        var match = AriaProgressRx.Match(data);
        if (!match.Success)
        {
            return false;
        }

        if (double.TryParse(match.Groups["pct"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var pct))
        {
            job.Progress = pct;
        }

        if (double.TryParse(match.Groups["speed"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var speed))
        {
            job.Speed = FormatSpeed(speed, match.Groups["unit"].Value);
        }

        return true;
    }

    private static bool TryUpdatePercentFromText(Job job, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var cleaned = text.Trim().TrimEnd('%');
        if (double.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out var pct))
        {
            job.Progress = pct;
            return true;
        }

        return false;
    }

    private static bool TryParseBytes(string text, out long bytes)
    {
        bytes = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        return long.TryParse(text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out bytes);
    }
}
