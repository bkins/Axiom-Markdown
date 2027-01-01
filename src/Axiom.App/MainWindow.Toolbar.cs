using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly Dictionary<string, Control> _toolbarControls = new(StringComparer.Ordinal);
    private readonly WorkbenchCommandPanel _topCommands = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly WorkbenchCommandPanel _documentCommands = new() { Margin = new Thickness(6, 2) };
    private readonly StackPanel _sideCommands = new() { Spacing = 3 };
    private readonly Border _sideCommandHost = new()
                                              {
                                                  Width     = 48
                                                , Padding   = new Thickness(3)
                                                , IsVisible = false
                                              };
    private static readonly WorkbenchToolbarCommand[] ToolbarCommands =
    [
        new("folder.open", "Open Workspace", "Open or switch Workspace")
      , new("document.new", "New document", "New document")
      , new("document.open", "Open document", "Open document")
      , new("document.save", "Save", "Save document")
      , new("editor.insertImage", "Insert image", "Insert a recoverable image snapshot")
      , new("editor.pasteImage", "Paste image", "Insert a clipboard bitmap snapshot")
      , new("navigation.back", "Navigate back", "Previous document location")
      , new("navigation.forward", "Navigate forward", "Forward document location")
      , new("view.reading", "Reading mode", "Toggle reading mode")
      , new("view.scrollSync", "Synchronized scrolling", "Toggle synchronized scrolling")
      , new("view.previewAtCaret", "Preview at caret", "Show preview at editor caret")
      , new("application.settings", "Settings", "Application settings")
    ];

    private void RegisterToolbarCommands()
    {
        _toolbarControls.Add("folder.open", CommandIconButton("folder.open", "Open Workspace", "Open or switch Workspace", "open"));
        _toolbarControls.Add("document.new", CommandIconButton("document.new", "New document", "New unsaved document", "new"));
        _toolbarControls.Add("document.open", CommandIconButton("document.open", "Open document", "Open Markdown", "open"));
        _toolbarControls.Add("document.save", CommandIconButton("document.save", "Save document", "Save document", "save"));
        _toolbarControls.Add("editor.insertImage", CommandIconButton("editor.insertImage", "Insert image", "Insert an image snapshot; original file retained", "image"));
        _toolbarControls.Add("editor.pasteImage", CommandIconButton("editor.pasteImage", "Paste clipboard image", "Insert a bitmap snapshot; Save creates owned image files", "paste"));
        _toolbarControls.Add("navigation.back", CommandIconButton("navigation.back", "Navigate back", "Previous document location", "back"));
        _toolbarControls.Add("navigation.forward", CommandIconButton("navigation.forward", "Navigate forward", "Forward document location", "forward"));
        _readingMode = CommandIconButton("view.reading", "Toggle reading mode", "Toggle reading mode", "eye");
        _toolbarControls.Add("view.reading", _readingMode);
        _toolbarControls.Add("view.scrollSync", CommandToggleButton("view.scrollSync", "Scroll synchronization", "Synchronize split editor and preview scrolling", "sync"));
        _toolbarControls.Add("view.previewAtCaret", CommandIconButton("view.previewAtCaret", "Show preview at editor caret", "Navigate preview to the caret's Markdown block", "target"));
        _toolbarControls.Add("application.settings", CommandIconButton("application.settings", "Application settings", "Editor and appearance settings", "settings"));
        _sideCommandHost.Child = new ScrollViewer
                                {
                                    Content                       = _sideCommands
                                  , HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
                                  , VerticalScrollBarVisibility   = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
                                };
    }

    private Button CommandIconButton(string commandId, string name, string hint, string icon)
    {
        var button = new Button { Content = new WorkbenchIcon(WorkbenchIcons.GeometryFor(icon)) };
        button.Classes.Add("toolbar-icon");
        Avalonia.Automation.AutomationProperties.SetName(button, name);
        ToolTip.SetTip(button, hint);
        _sharedPresenter.Bind(button, commandId);
        return button;
    }

    private ToggleButton CommandToggleButton(string commandId, string name, string hint, string icon)
    {
        var button = new ToggleButton { Content = new WorkbenchIcon(WorkbenchIcons.GeometryFor(icon)) };
        button.Classes.Add("toolbar-icon");
        Avalonia.Automation.AutomationProperties.SetName(button, name);
        ToolTip.SetTip(button, hint);
        _sharedPresenter.Bind(button, commandId);
        return button;
    }

    private void ApplyToolbarPreferences()
    {
        if (_toolbarControls.Count == 0)
        {
            return;
        }
        var chosen = _preferences.ToolbarCommands.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var topIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "folder.open"
          , "navigation.back"
          , "navigation.forward"
          , "application.settings"
        };
        var topControls = _toolbarControls.Where(entry => topIds.Contains(entry.Key))
                                           .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal);
        var documentControls = _toolbarControls.Where(entry => !topIds.Contains(entry.Key))
                                                .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal);
        WorkbenchToolbarLayout.Apply(_topCommands
                                    , _sideCommands
                                    , topControls
                                    , chosen.Where(topIds.Contains).ToArray()
                                    , WorkbenchToolbarPlacement.Top);
        WorkbenchToolbarLayout.Apply(_documentCommands
                                    , _sideCommands
                                    , documentControls
                                    , chosen.Where(commandId => !topIds.Contains(commandId)).ToArray()
                                    , _preferences.ToolbarOnSide ? WorkbenchToolbarPlacement.Side : WorkbenchToolbarPlacement.Top);
        _documentCommands.IsVisible = !_preferences.ToolbarOnSide && _documentCommands.Children.Any(control => control.IsVisible);
        _sideCommandHost.IsVisible = _preferences.ToolbarOnSide && _sideCommands.Children.Any(control => control.IsVisible);
        WorkbenchDensity.Apply(_commandBar, [_topCommands, _sideCommands], _tabs, _preferences.CompactWorkbench);
    }

    private async Task CustomizeToolbarAsync()
    {
        ExitFocusedView();
        var dialog = new WorkbenchToolbarWindow(ToolbarCommands
                                              , Axiom.Infrastructure.MarkdownPreferences.DefaultToolbarCommands
                                              , _preferences.ToolbarCommands
                                              , _preferences.ToolbarOnSide ? WorkbenchToolbarPlacement.Side : WorkbenchToolbarPlacement.Top
                                              , _sharedCommands)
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
