using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using ClipForge.Core;
using Forms = System.Windows.Forms;

namespace ClipForge;

public partial class App : System.Windows.Application
{
    internal static Forms.NotifyIcon TrayIcon { get; private set; }
    internal static bool ExitRequested { get; private set; }
    private Forms.NotifyIcon _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        DispatcherUnhandledException += (_, args) =>
        {
            Logger.Log("UI exception: " + args.Exception);
            Notify.Fail("Unexpected error. See log for details.");
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                Logger.Log("Unhandled exception: " + ex);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Logger.Log("Unobserved task exception: " + args.Exception);
            args.SetObserved();
        };

        _tray = new Forms.NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Visible = true,
            Text = "ClipForge",
            ContextMenuStrip = BuildTrayMenu()
        };
        _tray.DoubleClick += (_, _) => ShowMainWindow();
        TrayIcon = _tray;

        MainWindow = new MainWindow();
        MainWindow.Show();

        _ = Task.Run(AutoUpdater.UpdateYtDlpAsync);
        _ = Task.Run(Updater.CheckAsync);
    }

    internal static void ShowMainWindow()
    {
        if (Current.MainWindow == null)
        {
            Current.MainWindow = new MainWindow();
        }

        var window = Current.MainWindow;
        window.Show();
        window.WindowState = WindowState.Normal;
        window.Activate();
    }

    internal static void RequestExit()
    {
        ExitRequested = true;
        Current.Dispatcher.Invoke(() => Current.Shutdown());
    }

    private static Forms.ContextMenuStrip BuildTrayMenu()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open ClipForge", null, (_, _) => ShowMainWindow());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => RequestExit());
        return menu;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_tray != null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }
        TrayIcon = null;
        base.OnExit(e);
    }

    private static Icon LoadTrayIcon()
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
