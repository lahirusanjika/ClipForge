using System;
using System.Drawing;
using System.IO;
using Forms = System.Windows.Forms;

namespace ClipForge.Core;

public static class Notify
{
    public static void Done(string m) => Show(m, Forms.ToolTipIcon.Info);
    public static void Fail(string m) => Show(m, Forms.ToolTipIcon.Error);
    public static void Info(string m) => Show(m, Forms.ToolTipIcon.Info);

    private static void Show(string m, Forms.ToolTipIcon iconType)
    {
        if (global::ClipForge.App.TrayIcon != null)
        {
            global::ClipForge.App.TrayIcon.ShowBalloonTip(2000, "ClipForge", m, iconType);
            return;
        }

        var temp = new Forms.NotifyIcon
        {
            Icon = LoadIcon(),
            Visible = true
        };
        temp.ShowBalloonTip(2000, "ClipForge", m, iconType);

        var timer = new Forms.Timer { Interval = 2500 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            timer.Dispose();
            temp.Dispose();
        };
        timer.Start();
    }

    private static Icon LoadIcon()
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "clipforge.ico");
        if (File.Exists(iconPath))
        {
            try
            {
                return new Icon(iconPath);
            }
            catch
            {
            }
        }
        return SystemIcons.Application;
    }
}
