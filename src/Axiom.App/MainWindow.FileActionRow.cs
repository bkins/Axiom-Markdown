using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Axiom.Core;
using Axiom.Ui;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly WorkbenchActionRow _fileActionRow = new();
    private readonly Button _fileActionToggle = new();
    private IWorkbenchCommandSource? _fileActionSource;

    private void InitializeFileActionRow()
    {
        _fileActionToggle.Classes.Add("toolbar-icon");
        _fileActionToggle.Click += async (_, _) => await ToggleFileActionRowAsync();
        RefreshFileActionRow();
    }

    private Task ToggleFileActionRowAsync()
    {
        ExitFocusedView();
        _preferences = _preferences with { ShowWorkspaceActions = !_preferences.ShowWorkspaceActions };
        ApplyPreferences();
        return Task.CompletedTask;
    }

    private void RefreshFileActionRow()
    {
        var selected = SelectedFolderItems();
        var node = selected.Length == 1 ? selected[0] : null;
        var commands = selected.Length > 1 ? BuildBatchExplorerCommands(selected) : BuildExplorerCommands(node);
        var hasFileMenu = _folder is not null && commands.Count > 0;
        var suppressed = _focusedView is FocusedViewMode.Zen or FocusedViewMode.Presentation;
        _fileActionToggle.IsVisible = hasFileMenu;
        _fileActionRow.ApplyVisibility(_preferences.ShowWorkspaceActions && hasFileMenu, suppressed);
        WorkbenchActionRow.ConfigureToggle(_fileActionToggle, _preferences.ShowWorkspaceActions);
        _fileActionRow.Actions.Children.Clear();
        _fileActionSource = new WorkbenchCommandSource(id => commands.FirstOrDefault(command => command.Id == id));
        if (!_preferences.ShowWorkspaceActions) return;
        var target = selected.Length > 1 ? selected.Length + " selected items" : node?.RelativePath ?? (_folder is null ? "Open a workspace to use file actions" : Path.GetFileName(_folder));
        AutomationProperties.SetName(_fileActionRow, "File actions for " + target);
        if (!hasFileMenu) return;
        var presenter = new WorkbenchCommandPresenter(_fileActionSource);
        foreach (var command in commands)
        {
            var button = new Button
            {
                Content   = new WorkbenchIcon(WorkbenchIcons.GeometryFor(FileActionIcon(command.Id, command.Title)))
              , MinWidth  = 30
              , MinHeight = 30
              , Margin    = new Thickness(2)
            };
            button.Classes.Add("toolbar-icon");
            AutomationProperties.SetName(button, command.Title + " — " + target);
            ToolTip.SetTip(button, command.Title + " — " + target);
            presenter.Bind(button, command.Id);
            _fileActionRow.Actions.Children.Add(button);
        }
    }

    private static string FileActionIcon(string commandId, string title)
    {
        return commandId switch
        {
            "workspace.openItem"             => "open"
          , "workspace.pinItem"               => title.StartsWith("Unpin", StringComparison.Ordinal) ? "unpin" : "pin"
          , "workspace.createDocument"        => "new"
          , "workspace.manage.createfolder"   => "folder-new"
          , "workspace.manage.rename"         => "edit"
          , "workspace.manage.move"           => "move"
          , "workspace.manage.duplicate"      => "copy"
          , "workspace.manage.recycle"        => "recycle"
          , "workspace.copyPath"              => "list"
          , "workspace.showFolderInExplorer"  => "open"
          , "workspace.showInExplorer"        => "open"
          , "workspace.refresh"               => "sync"
          , _ when commandId.Contains("paste", StringComparison.OrdinalIgnoreCase) => "paste"
          , _ when commandId.Contains("copy", StringComparison.OrdinalIgnoreCase)  => "copy"
          , _ when commandId.Contains("pin", StringComparison.OrdinalIgnoreCase)   => "pin"
          , _ => "list"
        };
    }
}
