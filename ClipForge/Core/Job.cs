using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ClipForge.Core;

public enum JobStatus { Waiting, Downloading, Done, Failed }

public class Job : INotifyPropertyChanged
{
    public string Url { get; set; }
    public Platform Platform { get; set; } = Platform.Unknown;
    public Preset Preset { get; set; }
    public bool FastMode { get; set; }
    public string CookiesPath { get; set; }
    public string CookiesBrowserId { get; set; }
    public DateTime AddedAt { get; } = DateTime.Now;

    private double _progress;
    private string _speed = "-";
    private string _title = "Fetching title...";
    private string _thumbnailUrl;
    private JobStatus _status = JobStatus.Waiting;

    public double Progress
    {
        get => _progress;
        set
        {
            var clamped = Math.Max(0, Math.Min(100, value));
            if (Math.Abs(_progress - clamped) < 0.01)
            {
                return;
            }
            _progress = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ProgressText));
            OnPropertyChanged(nameof(IsIndeterminate));
        }
    }

    public string Speed
    {
        get => _speed;
        set
        {
            if (_speed == value)
            {
                return;
            }
            _speed = value;
            OnPropertyChanged();
        }
    }

    public string Title
    {
        get => _title;
        set
        {
            if (_title == value)
            {
                return;
            }
            _title = value;
            OnPropertyChanged();
        }
    }

    public string ThumbnailUrl
    {
        get => _thumbnailUrl;
        set
        {
            if (_thumbnailUrl == value)
            {
                return;
            }
            _thumbnailUrl = value;
            OnPropertyChanged();
        }
    }

    public JobStatus Status
    {
        get => _status;
        set
        {
            if (_status == value)
            {
                return;
            }
            _status = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(IsIndeterminate));
        }
    }

    public int Attempts { get; set; }
    public int MaxRetries { get; set; } = 2;

    public string StatusText => Status switch
    {
        JobStatus.Waiting => "Waiting",
        JobStatus.Downloading => "Downloading",
        JobStatus.Done => "Done",
        JobStatus.Failed => "Failed",
        _ => "Unknown"
    };

    public bool IsIndeterminate => Status == JobStatus.Downloading && Progress <= 0;

    public string ProgressText
        => Status == JobStatus.Downloading || Status == JobStatus.Done
            ? $"{Progress:0}%"
            : "-";

    public event PropertyChangedEventHandler PropertyChanged;

    void OnPropertyChanged([CallerMemberName] string n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
