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
            if (eventArgs.TryGetPosition(editor.TextArea.TextView, out var point) && editor.TextArea.TextView.GetPosition(point + editor.TextArea.TextView.ScrollOffset) is { } position)
            {
                var offset = editor.Document.GetOffset(position.Line, position.Column);
                if (offset < editor.SelectionStart || offset > editor.SelectionStart + editor.SelectionLength)
                {
                    editor.Select(offset, 0);
                }
            }

            _tabs.SelectedItem = tab;
            BuildEditorContextMenu(editor).Open(editor);
            eventArgs.Handled = true;
        };
    }

    private ContextMenu BuildEditorContextMenu(TextEditor editor)
    {
        var menu = new ContextMenu();
        var presenter = new WorkbenchCommandPresenter(_sharedCommands);
        menu.Items.Add(presenter.CreateMenuItem("editor.undo", "Undo")!);
        menu.Items.Add(presenter.CreateMenuItem("editor.redo", "Redo")!);
        menu.Items.Add(new Separator());
        foreach (var commandId in new[] { "editor.cut", "editor.copy", "editor.paste", "editor.selectAll" })
        {
            menu.Items.Add(presenter.CreateMenuItem(commandId)!);
        }
        menu.Items.Add(new Separator());
        menu.Items.Add(presenter.CreateMenuItem("editor.find", "Find and replace…")!);
        var formatting = new MenuItem { Header = "Format" };
        foreach (var contribution in WorkbenchMarkdownActions.All)
        {
            var item = presenter.CreateMenuItem(contribution.CommandId, contribution.Title);
            if (item is not null)
            {
                formatting.Items.Add(item);
            }
        }
        menu.Items.Add(formatting);
        return menu;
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
        if (node?.IsPlaceholder == true) return;
        node = FolderFileActionTarget(node);
        SelectFolderContextTarget(node);

        BuildExplorerContextMenu(node).Open(item ?? (Control)_folderFiles);
        eventArgs.Handled = true;
    }

    private ContextMenu BuildExplorerContextMenu(WorkspaceTreeNode? node)
    {
        var menu = new ContextMenu();
        if (node?.IsPlaceholder == true) return menu;
        node = FolderFileActionTarget(node);
        var selected = SelectedFolderItems();
        var useSelection = node is not null && _folderFiles.SelectedItems.Contains(node);
        if (useSelection && selected.Length == 1) node = selected[0];
        var commands = useSelection && selected.Length > 1 ? BuildBatchExplorerCommands(selected) : BuildExplorerCommands(node);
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
