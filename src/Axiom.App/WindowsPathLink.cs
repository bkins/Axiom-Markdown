using System.Diagnostics;
using Avalonia.Controls;

namespace Axiom.App;

internal static class WindowsPathLink
{
    private const string Prefix = "file:";

    public static bool IsExplicit(string destination) =>
        destination.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

    internal static string ResolvePath(string destination)
    {
        if (!destination.StartsWith("file:///", StringComparison.OrdinalIgnoreCase)
            || destination.Any(character => char.IsControl(character) || character == '\\')
            || !Uri.TryCreate(destination, UriKind.Absolute, out var uri)
            || !uri.IsFile || uri.Host.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0)
        {
            throw new IOException("Use a local drive path such as file:///C:/Documents/Report.pdf.");
        }

        var path = Uri.UnescapeDataString(destination["file:///".Length..]);
        if (path.Length < 3 || !char.IsAsciiLetter(path[0]) || path[1] != ':' || path[2] != '/'
            || path[3..].Any(character => char.IsControl(character) || character is ':' or '\\' or '*' or '?' or '"' or '<' or '>' or '|'))
        {
            throw new IOException("The Windows link must point to a local drive path.");
        }

        return Path.GetFullPath(path.Replace('/', '\\'));
    }

    public static async Task OpenAsync(Window owner, string destination)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new IOException("Opening local paths this way requires Windows.");
        }

        var path = ResolvePath(destination);
        const string open = "Open in Windows";
        var choice = await ChoiceDialog.ShowAsync(owner
                                                 , "Open in Windows?"
                                                 , "Only open this path if you trust the document. Windows will open the folder or file using its registered handler.\n\n" + path
                                                 , open
                                                 , "Cancel");
        if (choice != open) return;

        if (Directory.Exists(path))
        {
            var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            var startInfo = new ProcessStartInfo(explorer);
            startInfo.ArgumentList.Add(path);
            using var process = Process.Start(startInfo);
            return;
        }

        if (!File.Exists(path)) throw new IOException("The linked folder or file is missing or inaccessible.");

        using var application = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
