using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using WpfApp = System.Windows.Application;
using System.Windows.Input;
using ClipForge.Core;
using ClipForge.Services;

namespace ClipForge.ViewModels;

public sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly QueueManager _queue;
    private readonly IFileDialogService _fileDialog;
    private readonly IShellService _shellService;
    private readonly ISettingsService _settingsService;
    private AppSettings _settings;
    private readonly RelayCommand _addLinksCommand;

    private string _inputText;
    private string _statusMessage = "Preset set to Turbo.";
    private Preset _selectedPreset = Preset.Turbo;
    private string _cookiesPath;
    private string _selectedBrowserId = "none";
    private bool _isFastMode;
    private int _queueCount;
    private bool _isQueueEmpty = true;

    public ObservableCollection<Job> Jobs => _queue.Jobs;
    public ICommand AddLinksCommand => _addLinksCommand;
    public ICommand ImportCommand { get; }
    public ICommand SetPresetCommand { get; }
    public ICommand OpenFolderCommand { get; }
    public ICommand SelectCookiesCommand { get; }
    public ICommand ClearCookiesCommand { get; }

    public IReadOnlyList<BrowserOption> BrowserOptions { get; }

    public string InputText
    {
        get => _inputText;
        set
        {
            if (SetField(ref _inputText, value))
            {
                _addLinksCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetField(ref _statusMessage, value);
    }

    public Preset SelectedPreset
    {
        get => _selectedPreset;
        set => SetField(ref _selectedPreset, value);
    }

    public string CookiesPath
    {
        get => _cookiesPath;
        set
        {
            if (SetField(ref _cookiesPath, value))
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    _selectedBrowserId = "none";
                    OnPropertyChanged(nameof(SelectedBrowserId));
                }
                OnPropertyChanged(nameof(HasCookies));
                SaveSettings();
            }
        }
    }

    public bool HasCookies
        => ((!string.IsNullOrWhiteSpace(CookiesPath) && File.Exists(CookiesPath))
            || (!string.IsNullOrWhiteSpace(SelectedBrowserId)
                && !SelectedBrowserId.Equals("none", StringComparison.OrdinalIgnoreCase)));

    public string SelectedBrowserId
    {
        get => _selectedBrowserId;
        set
        {
            if (SetField(ref _selectedBrowserId, value))
            {
                if (!string.IsNullOrWhiteSpace(value) && !value.Equals("none", StringComparison.OrdinalIgnoreCase))
                {
                    _cookiesPath = null;
                    OnPropertyChanged(nameof(CookiesPath));
                }
                OnPropertyChanged(nameof(HasCookies));
                SaveSettings();
            }
        }
    }

    public bool IsFastMode
    {
        get => _isFastMode;
        set
        {
            if (SetField(ref _isFastMode, value))
            {
                StatusMessage = value ? "Fast Mode enabled." : "Fast Mode disabled.";
                SaveSettings();
            }
        }
    }

    public int QueueCount
    {
        get => _queueCount;
        private set => SetField(ref _queueCount, value);
    }

    public bool IsQueueEmpty
    {
        get => _isQueueEmpty;
        private set => SetField(ref _isQueueEmpty, value);
    }

    public string VersionText { get; }

    public MainViewModel()
    {
        _fileDialog = new FileDialogService();
        _shellService = new ShellService();
        _settingsService = new SettingsService();
        _settings = _settingsService.Load();

        _cookiesPath = _settings.CookiesPath;
        _isFastMode = _settings.FastMode;
        _selectedBrowserId = string.IsNullOrWhiteSpace(_settings.CookiesBrowserId) ? "none" : _settings.CookiesBrowserId;

        BrowserOptions = new[]
        {
            new BrowserOption("none", "Browser Cookies: Off"),
            new BrowserOption("auto", "Auto (Default Browser)"),
            new BrowserOption("chrome", "Chrome"),
            new BrowserOption("edge", "Edge"),
            new BrowserOption("firefox", "Firefox"),
            new BrowserOption("brave", "Brave"),
            new BrowserOption("opera", "Opera"),
            new BrowserOption("vivaldi", "Vivaldi"),
            new BrowserOption("chromium", "Chromium")
        };

        _queue = new QueueManager(WpfApp.Current.Dispatcher, maxParallel: 3);
        Jobs.CollectionChanged += JobsOnCollectionChanged;
        UpdateQueueState();

        VersionText = "v" + Updater.GetLocalVersion();

        _addLinksCommand = new RelayCommand(AddLinks, CanAddLinks);
        ImportCommand = new AsyncRelayCommand(ImportAsync);
        SetPresetCommand = new RelayCommand<Preset>(SetPreset);
        OpenFolderCommand = new RelayCommand(OpenDownloadFolder);
        SelectCookiesCommand = new RelayCommand(SelectCookiesFile);
        ClearCookiesCommand = new RelayCommand(ClearCookies);
    }

    private bool CanAddLinks() => !string.IsNullOrWhiteSpace(InputText);

    private void AddLinks()
    {
        var links = BulkImporter.FromText(InputText);
        if (links.Count == 0)
        {
            StatusMessage = "No valid links found.";
            return;
        }

        foreach (var url in links)
        {
            var job = new Job
            {
                Url = url,
                Platform = PlatformDetector.Detect(url),
                Preset = SelectedPreset,
                FastMode = IsFastMode,
                CookiesPath = CookiesPath,
                CookiesBrowserId = SelectedBrowserId
            };
            _queue.Enqueue(job);
        }

        StatusMessage = $"Added {links.Count} item(s) to the queue.";
        InputText = string.Empty;
    }

    private async Task ImportAsync()
    {
        var path = _fileDialog.OpenImportFile();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var links = await BulkImporter.FromFileAsync(path);
        if (links.Count == 0)
        {
            StatusMessage = "No valid links found in file.";
            return;
        }

        foreach (var url in links)
        {
            var job = new Job
            {
                Url = url,
                Platform = PlatformDetector.Detect(url),
                Preset = SelectedPreset,
                FastMode = IsFastMode,
                CookiesPath = CookiesPath,
                CookiesBrowserId = SelectedBrowserId
            };
            _queue.Enqueue(job);
        }

        StatusMessage = $"Imported {links.Count} item(s) from file.";
    }

    private void SetPreset(Preset preset)
    {
        SelectedPreset = preset;
        StatusMessage = $"Preset set to {preset}.";
    }

    private void SelectCookiesFile()
    {
        var path = _fileDialog.OpenCookiesFile();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        CookiesPath = path;
        StatusMessage = "Cookies file loaded.";
    }

    private void ClearCookies()
    {
        CookiesPath = null;
        SelectedBrowserId = "none";
        StatusMessage = "Cookies cleared.";
    }

    private void OpenDownloadFolder()
    {
        try
        {
            var platforms = Jobs.Select(j => j.Platform)
                .Where(p => p != Platform.Unknown)
                .Distinct()
                .ToList();

            var target = platforms.Count == 1
                ? FolderResolver.Resolve(platforms[0])
                : FolderResolver.GetRoot();

            _shellService.OpenFolder(target);
            StatusMessage = "Opened download folder.";
        }
        catch (Exception ex)
        {
            Logger.Log($"Open folder failed: {ex.Message}");
            StatusMessage = "Failed to open download folder.";
        }
    }

    private void JobsOnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        => UpdateQueueState();

    private void UpdateQueueState()
    {
        QueueCount = Jobs.Count;
        IsQueueEmpty = Jobs.Count == 0;
    }

    private void SaveSettings()
    {
        _settings ??= new AppSettings();
        _settings.CookiesPath = CookiesPath;
        _settings.CookiesBrowserId = SelectedBrowserId;
        _settings.FastMode = IsFastMode;
        _settingsService.Save(_settings);
    }

    public void Dispose()
    {
        _queue.Dispose();
    }
}
