namespace Axiom.App;

public sealed partial class MainWindow
{
    private void InitializeToolRail()
    {
        _toolRail.SetActions([
            new("outline", "Toggle document outline", "≡", () => _sharedCommands.ExecuteAsync("view.outline"), () => GetMenuAvailability("view.outline", null))
          , new("search", "Search workspace contents", "⌕", () => _sharedCommands.ExecuteAsync("view.contentSearch"), () => GetMenuAvailability("view.contentSearch", null))
          , new("help", "Offline User Guide", "?", () => _sharedCommands.ExecuteAsync("help.home"), () => GetMenuAvailability("help.home", null), SeparatorBefore: true)
          , new("reset", "Reset pane layout", "⊞", () => _sharedCommands.ExecuteAsync("view.resetLayout"), () => GetMenuAvailability("view.resetLayout", null))
        ]);
    }
}
