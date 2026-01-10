using System;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using ClipForge.Services;

namespace ClipForge.Core;

public class QueueManager : IDisposable
{
    private readonly ObservableCollection<Job> _jobs = new();
    private readonly ConcurrentQueue<Job> _pending = new();
    private readonly SemaphoreSlim _signal = new(0);
    private readonly CancellationTokenSource _cts = new();
    private readonly Dispatcher _dispatcher;
    private readonly List<Task> _workers = new();
    private readonly int _workerCount;

    public ObservableCollection<Job> Jobs => _jobs;

    public QueueManager(Dispatcher dispatcher, int maxParallel = 1)
    {
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _workerCount = Math.Max(1, maxParallel);
        for (var i = 0; i < _workerCount; i++)
        {
            _workers.Add(Task.Run(WorkerLoopAsync));
        }
    }

    public void Enqueue(Job job)
    {
        if (job == null)
        {
            return;
        }

        job.Status = JobStatus.Waiting;
        _dispatcher.Invoke(() => _jobs.Add(job));
        _pending.Enqueue(job);
        _signal.Release();
        _ = PrefetchMetadataAsync(job);
    }

    private async Task PrefetchMetadataAsync(Job job)
    {
        try
        {
            var meta = await MetadataService.Fetch(job.Url, job.CookiesPath, job.CookiesBrowserId);
            if (!string.IsNullOrWhiteSpace(meta.title))
            {
                job.Title = meta.title;
            }
            if (!string.IsNullOrWhiteSpace(meta.thumb))
            {
                job.ThumbnailUrl = meta.thumb;
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"Metadata prefetch failed: {ex.Message}");
            if (string.IsNullOrWhiteSpace(job.Title) || job.Title.StartsWith("Fetching", StringComparison.OrdinalIgnoreCase))
            {
                job.Title = job.Url;
            }
        }
    }

    private async Task WorkerLoopAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                await _signal.WaitAsync(_cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            if (_pending.TryDequeue(out var job))
            {
                await ProcessJobAsync(job, _cts.Token);
            }
        }
    }

    private async Task ProcessJobAsync(Job job, CancellationToken token)
    {
        job.Status = JobStatus.Downloading;
        job.Progress = 0;
        job.Speed = "-";

        try
        {
            await EngineRunner.Run(job, token);
            job.Status = JobStatus.Done;
            job.Progress = 100;
            Notify.Done($"Completed: {job.Title}");
        }
        catch (Exception ex)
        {
            Logger.Log($"Download failed: {ex.Message}");
            job.Attempts++;
            if (job.Attempts <= job.MaxRetries)
            {
                job.Status = JobStatus.Waiting;
                Notify.Fail($"Retrying ({job.Attempts}/{job.MaxRetries})...");
                _pending.Enqueue(job);
                _signal.Release();
            }
            else
            {
                job.Status = JobStatus.Failed;
                Notify.Fail("Download failed.");
            }
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        for (var i = 0; i < _workerCount; i++)
        {
            _signal.Release();
        }
        try
        {
            Task.WaitAll(_workers.ToArray(), 2000);
        }
        catch
        {
        }
        _cts.Dispose();
        _signal.Dispose();
    }
}
