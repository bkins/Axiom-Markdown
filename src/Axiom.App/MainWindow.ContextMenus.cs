using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.VisualTree;
using AvaloniaEdit;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private Control? _keyboardContextTarget;
    private ContextMenu? _keyboardContextMenu;
    private void OnContextMenuKeyUp(object?      sender
                                  , KeyEventArgs eventArgs)
    {
        if (eventArgs.Key is not Key.F10 and not Key.Apps || _keyboardContextTarget is not { } target)
        {
            return;
        }

        _keyboardContextTarget = null;
        eventArgs.Handled      = true;
        var menu = target is WorkbenchTabHeader { Tag: EditorTab tab }
            ? BuildTabContextMenu(tab)
            : ReferenceEquals(target, _folderFiles)
                ? BuildExplorerContextMenu(_folderFiles.SelectedItem as WorkspaceTreeNode)
                : ReferenceEquals(target, Current?.Editor) ? BuildEditorContextMenu(Current!.Editor) : null;
        if (menu is null)
        {
            return;
        }

        _keyboardContextMenu?.Close();
        _keyboardContextMenu = menu;
        menu.Closed += (_, _) =>
        {
            if (ReferenceEquals(_keyboardContextMenu, menu))
            {
                _keyboardContextMenu = null;
            }
        };
        menu.Open(target);
    }

    private MenuItem ContextAction(string                                  commandId
                                 , string                                  label
                                 , Func<Task>                              action
                                 , Func<WorkbenchCommandAvailability>       availability)
    {
        var source = new WorkbenchCommandSource(id => id == commandId
            ? new WorkbenchCommand(commandId, label, () => RunAsync(action), availability)
            : null);
        return new WorkbenchCommandPresenter(source).CreateMenuItem(commandId)!;
    }

    private void WireEditorContextMenu(EditorTab tab)
    {
        tab.Editor.ContextRequested += (_, eventArgs) =>
        {
            var editor = tab.Editor;
            WorkbenchEditorContextSession.ApplyPointerTarget(editor, eventArgs.TryGetPosition(editor.TextArea.TextView, out var point) ? point : null);

            _tabs.SelectedItem = tab;
            _keyboardContextMenu?.Close();
            var menu = BuildEditorContextMenu(editor);
            _keyboardContextMenu = menu;
            menu.Closed += (_, _) =>
            {
                if (ReferenceEquals(_keyboardContextMenu, menu)) _keyboardContextMenu = null;
            };
            menu.Open(editor);
            eventArgs.Handled = true;
        };
    }

    private ContextMenu BuildEditorContextMenu(TextEditor editor)
    {
        var tab = Documents.FirstOrDefault(candidate => ReferenceEquals(candidate.Editor, editor));
        var session = new WorkbenchEditorContextSession(editor, () => tab is not null && ReferenceEquals(Current, tab)
            && _items.Contains(tab) && !_closing, () => !_busy);
        var menu = WorkbenchEditorContextMenu.Create(_sharedCommands, session);
        ApplyImmediateMarkdownContextLabels(menu);
        if (tab is not null) AddSpellingMenu(menu, tab);
        return menu;
    }

    private static void ApplyImmediateMarkdownContextLabels(ContextMenu menu)
    {
        var insertGroup = menu.Items.OfType<MenuItem>().FirstOrDefault(group => Equals(group.Header, "Insert"));
        var pasteImage = insertGroup?.Items.OfType<MenuItem>()
            .FirstOrDefault(item => WorkbenchCommandPresenter.GetCommandId(item) == "editor.pasteImage");
        if (pasteImage is null)
        {
            return;
        }

        pasteImage.Header = "Paste image";
        AutomationProperties.SetName(pasteImage, "Paste image");
    }

    private static TreeViewItem? ExplorerItem(object? source)
    {
        return source is Control control ? control as TreeViewItem ?? control.GetVisualAncestors().OfType<TreeViewItem>().FirstOrDefault() : null;
    }

    private void ShowExplorerContextMenu(object?                   sender
                                       , ContextRequestedEventArgs eventArgs)
    {
        var item = ExplorerItem(eventArgs.Source);
        var node = item?.DataContext as WorkspaceTreeNode;
        if (node?.IsPlaceholder == true || node?.IsGroup == true) return;
        node = FolderFileActionTarget(node);
        SelectFolderContextTarget(node);

        BuildExplorerContextMenu(node).Open(item ?? (Control)_folderFiles);
        eventArgs.Handled = true;
    }

    private ContextMenu BuildExplorerContextMenu(WorkspaceTreeNode? node)
    {
        if (node?.IsPlaceholder == true || node?.IsGroup == true) return new ContextMenu();
        node = FolderFileActionTarget(node);
        var selected = SelectedFolderItems();
        var useSelection = node is not null && _folderFiles.SelectedItems.Contains(node);
        if (useSelection && selected.Length == 1) node = selected[0];
        var commands = useSelection && selected.Length > 1 ? BuildBatchExplorerCommands(selected) : BuildExplorerCommands(node);
        return BuildFileActionContextMenu(commands);
    }

    private ContextMenu BuildDocumentFileContextMenu(EditorTab tab)
    {
        return BuildFileActionContextMenu(BuildDocumentFileCommands(tab));
    }

    private IReadOnlyList<WorkbenchCommand> BuildDocumentFileCommands(EditorTab tab)
    {
        var folder = _folder;
        var path   = tab.Session.Path;
        if (folder is null || path is null || !WorkspacePathBoundary.Contains(folder, path))
        {
            return [];
        }

        var node = new WorkspaceTreeNode(Path.GetFileName(path), Path.GetRelativePath(folder, path), true, []);
        return BuildExplorerCommands(node).Select(command => command with
        {
            Availability = () =>
            {
                var available = command.Availability();
                if (!available.Enabled) return available;
                if (!_items.Contains(tab) || !SamePath(tab.Session.Path, path) || !SamePath(_folder, folder))
                {
                    return new(false, "The document or workspace changed. Open the menu again.");
                }
                if (command.Id.StartsWith("workspace.manage.", StringComparison.Ordinal)
                    && (tab.Session.IsDirty || tab.Session.Conflict is not null))
                {
                    return new(false, "Save the target document and resolve its conflict before changing its file.");
                }
                return available;
            }
        }).ToArray();
    }

    private static ContextMenu BuildFileActionContextMenu(IReadOnlyList<WorkbenchCommand> commands)
    {
        var menu = new ContextMenu();
        var source = new WorkbenchCommandSource(id => commands.FirstOrDefault(command => command.Id == id));
        var presenter = new WorkbenchCommandPresenter(source);
        foreach (var command in commands)
        {
            if (command.Id is "workspace.manage.rename" or "workspace.copyPath") menu.Items.Add(new Separator());
            menu.Items.Add(presenter.CreateMenuItem(command.Id)!);
        }
        return menu;
    }
}
