using Win32 = Microsoft.Win32;

namespace ClipForge.Services;

public interface IFileDialogService
{
    string OpenImportFile();
    string OpenCookiesFile();
}

public sealed class FileDialogService : IFileDialogService
{
    public string OpenImportFile()
    {
        var dialog = new Win32.OpenFileDialog
        {
            Title = "Import Links",
            Filter = "Text or CSV Files|*.txt;*.csv|All Files|*.*",
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string OpenCookiesFile()
    {
        var dialog = new Win32.OpenFileDialog
        {
            Title = "Select Cookies File",
            Filter = "Cookies Files|*.txt;*.cookies|All Files|*.*",
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
