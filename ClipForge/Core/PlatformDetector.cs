using System;

namespace ClipForge.Core;

public enum Platform { YouTube, TikTok, Instagram, Unknown }

public static class PlatformDetector
{
    public static Platform Detect(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return Platform.Unknown;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return Platform.Unknown;

        var host = uri.Host.ToLowerInvariant();
        if (host.Contains("youtube") || host.Contains("youtu.be")) return Platform.YouTube;
        if (host.Contains("tiktok")) return Platform.TikTok;
        if (host.Contains("instagram")) return Platform.Instagram;
        return Platform.Unknown;
    }
}
