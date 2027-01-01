namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task ConfigureExplorerWorkspaceMenuAsync()
    {
        if (OperatingSystem.IsWindows())
        {
            await new ExplorerWorkspaceMenuWindow("Markdown").ShowDialog(this);
        }
    }
}
