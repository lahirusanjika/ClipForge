using System;
using System.Diagnostics;
using System.IO;
using ClipForge.Core;

namespace ClipForge.Services;

public interface IShellService
{
    void OpenFolder(string path);
}

public sealed class ShellService : IShellService
{
    public void OpenFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(path);
            var psi = new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            };
            Process.Start(psi);
        }
        catch (Exception ex)
        {
            Logger.Log($"Open folder failed: {ex.Message}");
        }
    }
}
