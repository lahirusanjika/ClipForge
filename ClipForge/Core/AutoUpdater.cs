using System;
using System.Threading;
using System.Threading.Tasks;

namespace ClipForge.Core;

public static class AutoUpdater
{
    public static async Task UpdateYtDlpAsync()
    {
        try
        {
            await ToolManager.GetYtDlpPathAsync(CancellationToken.None);
            await ToolManager.GetFfmpegPathAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            Logger.Log($"Tool warmup failed: {ex.Message}");
        }
    }
}
