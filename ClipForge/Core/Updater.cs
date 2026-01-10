using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;

namespace ClipForge.Core;

public static class Updater
{
    private static readonly string RemoteVersionUrl = "https://raw.githubusercontent.com/lahirusanjika/ClipForge/main/version.txt";
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public static async Task CheckAsync()
    {
        try
        {
            var local = GetLocalVersion();
            var remote = (await Http.GetStringAsync(RemoteVersionUrl)).Trim();

            if (Version.TryParse(local, out var localVersion)
                && Version.TryParse(remote, out var remoteVersion)
                && remoteVersion > localVersion)
            {
                Logger.Log($"Update available: {remoteVersion}");
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"Version check failed: {ex.Message}");
        }
    }

    public static string GetLocalVersion()
    {
        try
        {
            var localPath = Path.Combine(AppContext.BaseDirectory, "version.txt");
            if (File.Exists(localPath))
            {
                return File.ReadAllText(localPath).Trim();
            }
        }
        catch
        {
        }

        return Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0";
    }
}
