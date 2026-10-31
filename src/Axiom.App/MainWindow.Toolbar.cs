using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly Dictionary<string, Control> _toolbarControls = new(StringComparer.Ordinal);
    private readonly WorkbenchCommandPanel _topCommands = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel _sideCommands = new() { Spacing = 3 };
    private readonly Border _sideCommandHost = new()
                                              {
                                                  Width     = 48
                                                , Padding   = new Thickness(3)
                                                , IsVisible = false
                                              };
    private static readonly WorkbenchToolbarCommand[] ToolbarCommands =
    [
        new("document.new", "New document", "New document")
      , new("document.open", "Open document", "Open document")
      , new("document.save", "Save", "Save document")
      , new("view.reading", "Reading mode", "Toggle reading mode")
      , new("application.settings", "Settings", "Application settings")
    ];

    private void RegisterToolbarCommands()
    {
        _toolbarControls.Add("document.new", IconButton("New document", "New unsaved document — Ctrl+N", WorkbenchIcons.GeometryFor("new"), NewAsync));
        _toolbarControls.Add("document.open", IconButton("Open document", "Open Markdown — Ctrl+O", WorkbenchIcons.GeometryFor("open"), OpenPickerAsync));
        _toolbarControls.Add("document.save", IconButton("Save document", "Save document — Ctrl+S", WorkbenchIcons.GeometryFor("save"), () => SaveAsync(Current, false)));
        _readingMode = IconButton("Toggle reading mode", "Reading mode — Ctrl+Shift+R", WorkbenchIcons.GeometryFor("eye"), ToggleReadingModeAsync);
        _toolbarControls.Add("view.reading", _readingMode);
        _toolbarControls.Add("application.settings", IconButton("Application settings", "Editor and appearance settings", WorkbenchIcons.GeometryFor("settings"), ShowEditorSettingsAsync));
        _sideCommandHost.Child = new ScrollViewer
                                {
                                    Content                       = _sideCommands
                                  , HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
                                  , VerticalScrollBarVisibility   = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
                                };
    }

    private void ApplyToolbarPreferences()
    {
        if (_toolbarControls.Count == 0)
        {
            return;
        }
        var placement = _preferences.ToolbarOnSide ? WorkbenchToolbarPlacement.Side : WorkbenchToolbarPlacement.Top;
        WorkbenchToolbarLayout.Apply(_topCommands
                                    , _sideCommands
                                    , _toolbarControls
                                    , _preferences.ToolbarCommands.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                    , placement);
        _sideCommandHost.IsVisible = _preferences.ToolbarOnSide && _sideCommands.Children.Any(control => control.IsVisible);
    }

    private async Task CustomizeToolbarAsync()
    {
        var dialog = new WorkbenchToolbarWindow(ToolbarCommands
                                              , Axiom.Infrastructure.MarkdownPreferences.DefaultToolbarCommands
                                              , _preferences.ToolbarCommands
                                              , _preferences.ToolbarOnSide ? WorkbenchToolbarPlacement.Side : WorkbenchToolbarPlacement.Top)
                     {
                         RequestedThemeVariant = RequestedThemeVariant
                     };
        var choice = await dialog.ShowDialog<string?>(this);
        if (choice is null)
        {
            return;
        }
        _preferences = _preferences with
                       {
                           ToolbarCommands = choice
                         , ToolbarOnSide   = dialog.Placement == WorkbenchToolbarPlacement.Side
                       };
        ApplyPreferences();
    }
}
