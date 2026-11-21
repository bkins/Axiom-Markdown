using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Axiom.Core;
using Axiom.Ui;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyUiFollowUpForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        checks["OpenWorkspaceButtonAppearsWithoutWorkspace"] = _openWorkspaceButton.IsVisible
            && Equals(_openWorkspaceButton.Content, "Open Workspace…");
        checks["FileActionToggleIsAbsentWithoutWorkspace"] = !_fileActionToggle.IsVisible && !_fileActionRow.IsVisible;

        var workspace = Path.Combine(root, "workspace");
        Directory.CreateDirectory(workspace);
        var path = Path.Combine(workspace, "Review.md");
        await File.WriteAllTextAsync(path, "# Review\n\nSaved content.\n");
        await SetFolderAsync(workspace);
        checks["FileActionToggleAppearsWithWorkspace"] = _fileActionToggle.IsVisible;
        await OpenAsync(path);
        var tab = Current!;
        await PreviewConditionForReviewAsync(tab, "document.body.textContent.includes('Saved content.')");
        checks["WorkspaceButtonHidesAndFileMenuStillSwitches"] = !_openWorkspaceButton.IsVisible
            && _sharedCommands.Find("folder.open")?.Availability().Enabled == true;

        var topControls = _topCommands.Children.OfType<Control>().Select(WorkbenchCommandPresenter.GetCommandId).ToArray();
        checks["TopChromeContainsOnlyAppAndWorkspaceActions"] = topControls.Where(commandId => commandId is not null)
            .All(commandId => commandId is "folder.open" or "navigation.back" or "navigation.forward" or "application.settings");
        checks["DocumentControlsAreBelowTopChrome"] = _toolbarControls["document.save"].Parent == _documentCommands
            && _toolbarControls["view.scrollSync"].Parent == _documentCommands;
        var originalPreferences = _preferences;
        _preferences = _preferences with
        {
            ToolbarCommands = "document.save,view.scrollSync,navigation.back,application.settings"
          , ToolbarOnSide = false
        };
        ApplyToolbarPreferences();
        checks["OlderCustomToolbarKeepsDocumentActionsBelowChrome"] = _toolbarControls["document.save"].Parent == _documentCommands
            && _toolbarControls["view.scrollSync"].Parent == _documentCommands
            && !_topCommands.Children.Contains(_toolbarControls["document.save"]);
        _preferences = originalPreferences;
        ApplyToolbarPreferences();

        _fileActionToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var fileButtons = _fileActionRow.Actions.Children.OfType<Button>().ToArray();
        checks["FileRowUsesIconsAndTargetAwareNames"] = fileButtons.Length > 0
            && fileButtons.All(button => button.Content is WorkbenchIcon
                && Avalonia.Automation.AutomationProperties.GetName(button)?.Contains("Review.md", StringComparison.Ordinal) == true)
            && !_fileActionRow.Actions.Children.OfType<TextBlock>().Any();

        var node = new WorkspaceTreeNode("Review.md", "Review.md", true, []);
        var explorerIds = BuildExplorerContextMenu(node).Items.OfType<MenuItem>()
            .Select(WorkbenchCommandPresenter.GetCommandId).Where(commandId => commandId is not null).ToArray();
        var tabMenu = BuildTabContextMenu(tab);
        var tabIds = tabMenu.Items.OfType<MenuItem>()
            .Select(WorkbenchCommandPresenter.GetCommandId).Where(commandId => commandId?.StartsWith("workspace.", StringComparison.Ordinal) == true).ToArray();
        checks["TabAndExplorerUseSameFileActions"] = explorerIds.SequenceEqual(tabIds)
            && tabMenu.Items.OfType<MenuItem>().Any(item => Equals(item.Tag, "document.close"));

        var toggle = (ToggleButton)_toolbarControls["view.scrollSync"];
        for (var attempt = 0; attempt < 30 && CreatePreviewScrollContext() is null; attempt++)
        {
            await Task.Delay(50);
        }
        checks["SplitPreviewIsReadyForScrolling"] = CreatePreviewScrollContext() is not null;
        checks["ScrollToggleStartsUnchecked"] = toggle.IsChecked == false;
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["ScrollToggleShowsControllerState"] = _previewScrollSynchronization.Enabled && toggle.IsChecked == true;
        _viewMode.SelectedIndex = 1;
        checks["EditorOnlyPausesWithoutClearingChoice"] = toggle.IsChecked == true && !toggle.IsEnabled;
        _viewMode.SelectedIndex = 0;

        if (_previewBrowser is null)
        {
            checks["NativePreviewRightClickShowsFileMenu"] = false;
            return checks;
        }

        await _previewBrowser.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent"
                                                             , "{\"type\":\"mousePressed\",\"x\":80,\"y\":80,\"button\":\"right\",\"clickCount\":1}");
        await _previewBrowser.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent"
                                                             , "{\"type\":\"mouseReleased\",\"x\":80,\"y\":80,\"button\":\"right\",\"clickCount\":1}");
        for (var attempt = 0; attempt < 20 && _previewContextMenu?.IsOpen != true; attempt++)
        {
            await Task.Delay(50);
        }
        var previewIds = _previewContextMenu?.Items.OfType<MenuItem>()
            .Select(WorkbenchCommandPresenter.GetCommandId).Where(commandId => commandId is not null).ToArray();
        checks["NativePreviewRightClickShowsFileMenu"] = _previewContextMenu?.IsOpen == true
            && previewIds is not null && explorerIds.SequenceEqual(previewIds);
        _previewContextMenu?.Close();
        checks["ProbePreservesSavedSource"] = await File.ReadAllTextAsync(path) == "# Review\n\nSaved content.\n"
            && tab.Session.Text == "# Review\n\nSaved content.\n";
        return checks;
    }
}
