using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ClipForge.Core;
using ClipForge.ViewModels;

namespace ClipForge;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private bool _trayNoticeShown;

    public MainWindow()
    {
        InitializeComponent();
        _vm = new MainViewModel();
        DataContext = _vm;
        UpdateMaxRestoreGlyph();
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        UpdateMaxRestoreGlyph();
        if (WindowState == WindowState.Minimized)
        {
            Hide();
            if (!_trayNoticeShown)
            {
                Notify.Info("ClipForge is running in the tray.");
                _trayNoticeShown = true;
            }
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!App.ExitRequested)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _vm.Dispose();
        base.OnClosed(e);
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        if (IsWindowButtonSource(e.OriginalSource as DependencyObject))
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void MaxRestore_Click(object sender, RoutedEventArgs e)
    {
        ToggleMaximize();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        App.RequestExit();
    }

    private void MainWindow_StateChanged(object sender, EventArgs e)
    {
        UpdateMaxRestoreGlyph();
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void UpdateMaxRestoreGlyph()
    {
        if (MaxRestoreGlyph == null)
        {
            return;
        }

        MaxRestoreGlyph.Text = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
    }

    private static bool IsWindowButtonSource(DependencyObject source)
    {
        while (source != null)
        {
            if (source is System.Windows.Controls.Button)
            {
                return true;
            }

            source = VisualTreeHelper.GetParent(source);
        }

        return false;
    }
}
