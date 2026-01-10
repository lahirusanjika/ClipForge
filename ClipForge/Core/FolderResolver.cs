using System;
using System.IO;

namespace ClipForge.Core;

public static class FolderResolver
{
    public static string GetRoot()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            "ClipForge");

        Directory.CreateDirectory(root);
        return root;
    }

    public static string Resolve(Platform p)
    {
        var root = GetRoot();

        var target = p switch
        {
            Platform.YouTube => Path.Combine(root, "YouTube"),
            Platform.TikTok => Path.Combine(root, "TikTok"),
            Platform.Instagram => Path.Combine(root, "Instagram"),
            _ => root
        };

        Directory.CreateDirectory(target);
        return target;
    }
}
