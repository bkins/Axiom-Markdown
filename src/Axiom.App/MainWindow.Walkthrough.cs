using System.Diagnostics;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal Func<string, Task>? WalkthroughLaunchForTesting { get; set; }

    private void OpenWalkthroughFromHelp()
    {
        _ = RunAsync(ShowWalkthroughAsync);
    }

    private async Task ShowWalkthroughAsync()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Walkthrough", "index.html");
        if (!File.Exists(path)) throw new FileNotFoundException("The offline walkthrough is missing from this package.", path);

        if (WalkthroughLaunchForTesting is { } launch)
        {
            await launch(path);
        }
        else
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }

        _status.Text = "Opened the offline captioned walkthrough in your browser.";
    }
}
