using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Axiom.Core;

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
        var suppressed = _focusedView is FocusedViewMode.Zen or FocusedViewMode.Presentation;
        _fileActionRow.ApplyVisibility(_preferences.ShowWorkspaceActions, suppressed);
        WorkbenchActionRow.ConfigureToggle(_fileActionToggle, _preferences.ShowWorkspaceActions);
        _fileActionRow.Actions.Children.Clear();
        var selected = SelectedFolderItems();
        var node = selected.Length == 1 ? selected[0] : null;
        var commands = selected.Length > 1 ? BuildBatchExplorerCommands(selected) : BuildExplorerCommands(node);
        _fileActionSource = new WorkbenchCommandSource(id => commands.FirstOrDefault(command => command.Id == id));
        if (!_preferences.ShowWorkspaceActions) return;
        var target = selected.Length > 1 ? selected.Length + " selected items" : node?.RelativePath ?? (_folder is null ? "Open a folder to use file actions" : Path.GetFileName(_folder));
        AutomationProperties.SetName(_fileActionRow, "File actions for " + target);
        _fileActionRow.Actions.Children.Add(new TextBlock
        {
            Text   = target
          , Margin = new Thickness(4, 6)
        });
        if (_folder is null) return;
        var presenter = new WorkbenchCommandPresenter(_fileActionSource);
        foreach (var command in commands)
        {
            var button = new Button
            {
                Content   = command.Title
              , MinWidth  = 30
              , MinHeight = 30
              , Margin    = new Thickness(2)
            };
            ToolTip.SetTip(button, command.Title + " — " + target);
            presenter.Bind(button, command.Id);
            _fileActionRow.Actions.Children.Add(button);
        }
    }
}
