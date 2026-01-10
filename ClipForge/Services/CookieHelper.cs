using System;
using System.IO;
using Microsoft.Win32;
using ClipForge.Core;

namespace ClipForge.Services;

public static class CookieHelper
{
    public static bool IsCookieError(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        var text = message.ToLowerInvariant();
        return text.Contains("cookie")
               && (text.Contains("could not copy")
                   || text.Contains("cookies-from-browser")
                   || text.Contains("cookie database")
                   || text.Contains("decrypt"));
    }

    public static string BuildCookiesArg(string cookiesPath, string browserId)
    {
        if (!string.IsNullOrWhiteSpace(cookiesPath))
        {
            if (!File.Exists(cookiesPath))
            {
                Logger.Log($"Cookies file not found: {cookiesPath}");
                return string.Empty;
            }

            return $" --cookies \"{cookiesPath}\"";
        }

        var resolvedBrowser = ResolveBrowserId(browserId);
        if (string.IsNullOrWhiteSpace(resolvedBrowser))
        {
            return string.Empty;
        }

        return $" --cookies-from-browser {resolvedBrowser}";
    }

    public static string ResolveBrowserId(string browserId)
    {
        if (string.IsNullOrWhiteSpace(browserId) || browserId.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (browserId.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            return DetectDefaultBrowserId();
        }

        return browserId;
    }

    private static string DetectDefaultBrowserId()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\http\UserChoice");
            var progId = key?.GetValue("ProgId") as string;
            if (string.IsNullOrWhiteSpace(progId))
            {
                return null;
            }

            var id = progId.ToLowerInvariant();
            if (id.Contains("chrome")) return "chrome";
            if (id.Contains("msedge")) return "edge";
            if (id.Contains("firefox")) return "firefox";
            if (id.Contains("brave")) return "brave";
            if (id.Contains("opera")) return "opera";
            if (id.Contains("vivaldi")) return "vivaldi";
            if (id.Contains("chromium")) return "chromium";
        }
        catch (Exception ex)
        {
            Logger.Log($"Default browser detect failed: {ex.Message}");
        }

        return null;
    }
}
