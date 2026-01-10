using System;
using System.IO;
using System.Text.Json;
using ClipForge.Core;

namespace ClipForge.Services;

public interface ISettingsService
{
    AppSettings Load();
    void Save(AppSettings settings);
}

public sealed class SettingsService : ISettingsService
{
    private readonly string _path;
    private readonly JsonSerializerOptions _options = new() { WriteIndented = true };

    public SettingsService()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ClipForge");
        Directory.CreateDirectory(folder);
        _path = Path.Combine(folder, "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_path))
            {
                return new AppSettings();
            }

            var json = File.ReadAllText(_path);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            Logger.Log($"Settings load failed: {ex.Message}");
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings ?? new AppSettings(), _options);
            File.WriteAllText(_path, json);
        }
        catch (Exception ex)
        {
            Logger.Log($"Settings save failed: {ex.Message}");
        }
    }
}
