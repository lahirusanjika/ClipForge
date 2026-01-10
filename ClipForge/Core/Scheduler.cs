namespace ClipForge.Core;

public static class Scheduler
{
    public static async Task RunAt(DateTime when, Func<Task> job)
    {
        var d = when - DateTime.Now;
        if (d > TimeSpan.Zero) await Task.Delay(d);
        await job();
    }
}
