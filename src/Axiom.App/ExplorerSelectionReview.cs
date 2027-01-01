using System.Runtime.InteropServices;

namespace Axiom.App;

internal static class ExplorerSelectionReview
{
    internal static async Task<bool> ExecuteAndVerifyAsync(string path, Func<Task> action)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        var existing = new HashSet<long>();
        foreach (dynamic window in shell.Windows())
        {
            try
            {
                existing.Add((long)window.HWND);
            }
            catch (COMException) { }
        }
        try
        {
            await action();
            for (var attempt = 0; attempt < 50; attempt++)
            {
                foreach (dynamic window in shell.Windows())
                {
                    try
                    {
                        if (existing.Contains((long)window.HWND)
                            || !string.Equals((string)window.Document.Folder.Self.Path, Path.GetDirectoryName(path), StringComparison.OrdinalIgnoreCase)) continue;
                        foreach (dynamic selected in window.Document.SelectedItems())
                        {
                            if (!string.Equals((string)selected.Path, path, StringComparison.OrdinalIgnoreCase)) continue;
                            window.Quit();
                            return true;
                        }
                    }
                    catch (COMException) { }
                }
                await Task.Delay(100);
            }
            return false;
        }
        finally
        {
            Marshal.FinalReleaseComObject(shell);
        }
    }
}
