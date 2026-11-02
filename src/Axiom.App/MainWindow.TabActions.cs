using Avalonia.Controls;
using Avalonia.Input.Platform;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private bool _selectingTab;

    private WorkbenchCommandAvailability TabMovementAvailability(int direction)
    {
        if (Current is { } tab && _items.IndexOf(tab) + direction >= 0 && _items.IndexOf(tab) + direction < _items.Count)
        {
            return WorkbenchCommandAvailability.Available;
        }
        return new(false, "The tab is already at this edge.");
    }

    private Task MoveCurrentTabAsync(int direction)
    {
        if (Current is { } tab) MoveTab(tab, _items.IndexOf(tab) + direction);
        return Task.CompletedTask;
    }

    private void MoveTab(EditorTab tab, int targetIndex)
    {
        var sourceIndex = _items.IndexOf(tab);
        if (sourceIndex < 0) return;
        var destination = Math.Clamp(targetIndex, 0, _items.Count - 1);
        if (sourceIndex == destination) return;
        var active = Current;
        _selectingTab = true;
        try
        {
            _items.Move(sourceIndex, destination);
            _tabs.SelectedItem = active;
        }
        finally
        {
            _selectingTab = false;
        }
        RememberTabOrder();
    }

    private ContextMenu BuildTabContextMenu(EditorTab tab)
    {
        var menu = new ContextMenu();
        WorkbenchCommandAvailability Availability()
        {
            var available = !_busy && !_closing && _items.Contains(tab);
            return new(available, available ? null : "This tab is unavailable or another operation is running.");
        }
        menu.Items.Add(ContextAction("document.close", "Close document", () => CloseTabAsync(tab), Availability));
        foreach (var (id, title, direction) in new[]
        {
            ("document.tabLeft", "Move tab left", -1)
          , ("document.tabRight", "Move tab right", 1)
        })
        {
            menu.Items.Add(ContextAction(id, title, () =>
            {
                MoveTab(tab, _items.IndexOf(tab) + direction);
                return Task.CompletedTask;
            }, () =>
            {
                var available = Availability();
                var index = _items.IndexOf(tab);
                return !available.Enabled || index + direction < 0 || index + direction >= _items.Count
                    ? new(false, available.Reason ?? "The tab is already at this edge.")
                    : available;
            }));
        }
        AddTabFileActions(menu, tab);
        return menu;
    }

    private void AddTabFileActions(ContextMenu menu, EditorTab tab)
    {
        var folder = _folder;
        var path = tab.Session.Path;
        var node = folder is not null && path is not null && WorkspacePathBoundary.Contains(folder, path)
            ? new WorkspaceTreeNode(Path.GetFileName(path), Path.GetRelativePath(folder, path), true, [])
            : null;
        WorkbenchCommandAvailability Availability(bool requiresClean)
        {
            if (_busy || _closing || !_items.Contains(tab)) return new(false, "This tab is unavailable or another operation is running.");
            if (node is null || folder is null || path is null || !File.Exists(path)
                || !WorkspacePathBoundary.Comparer.Equals(folder, _folder) || !SamePath(tab.Session.Path, path))
            {
                return new(false, "Open the document's containing folder before using these file actions.");
            }
            return requiresClean && (tab.Session.IsDirty || tab.Session.Conflict is not null)
                ? new(false, "Save the target document and resolve its conflict before changing its file.")
                : WorkbenchCommandAvailability.Available;
        }
        var files = new MenuItem { Header = "File actions" };
        void Add(string commandId, string title, Func<Task> action, bool requiresClean = true)
        {
            files.Items.Add(ContextAction(commandId, title, action, () => Availability(requiresClean)));
        }
        Add("workspace.manage.rename", "Rename…", () => RenameExplorerItemAsync(node!));
        Add("workspace.manage.move", "Move…", () => ChooseExplorerMoveAsync(node!));
        Add("workspace.manage.duplicate", "Duplicate…", () => DuplicateExplorerDocumentAsync(node!));
        Add("workspace.manage.recycle", "Recycle…", () => RecycleExplorerItemAsync(node!));
        Add(WorkbenchFileTransferActions.Copy.CommandId, WorkbenchFileTransferActions.Copy.Title, () => CopySavedWorkspaceItemAsync(node!), false);
        Add(WorkbenchFileTransferActions.CopyPath.CommandId, WorkbenchFileTransferActions.CopyPath.Title, async () =>
        {
            if (Clipboard is { } clipboard) await clipboard.SetTextAsync(path!);
        }, false);
        if (OperatingSystem.IsWindows()) Add(WorkbenchFileTransferActions.Reveal.CommandId, WorkbenchFileTransferActions.Reveal.Title, () => RevealExplorerItemAsync(node!), false);
        menu.Items.Add(files);
    }
}
