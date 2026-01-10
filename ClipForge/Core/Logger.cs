using System;
using System.IO;

namespace ClipForge.Core;

public static class Logger
{
    private static readonly object Sync = new();

    public static void Log(string m)
    {
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ClipForge");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "clipforge.log");

            lock (Sync)
            {
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {m}{Environment.NewLine}");
            }
        }
        catch
        {
        }
    }
}
